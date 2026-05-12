namespace MCP_ServerDemo.RAG.Services;

using MCP_ServerDemo.RAG.Models;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

/// <summary>
/// Retrieval-Augmented Generation service combining document retrieval with LLM generation.
/// Uses batch embedding operations for improved performance.
/// </summary>
public class RAGService : IRAGService
{
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorStore _vectorStore;
    private readonly IDocumentLoader _documentLoader;
    private readonly Kernel _kernel;
    private readonly ILogger<RAGService> _logger;

    private const int DefaultChunkSize = 1000;
    private const int DefaultChunkOverlap = 100;

    public RAGService(
        IEmbeddingService embeddingService,
        IVectorStore vectorStore,
        IDocumentLoader documentLoader,
        Kernel kernel,
        ILogger<RAGService> logger)
    {
        _embeddingService = embeddingService ?? throw new ArgumentNullException(nameof(embeddingService));
        _vectorStore = vectorStore ?? throw new ArgumentNullException(nameof(vectorStore));
        _documentLoader = documentLoader ?? throw new ArgumentNullException(nameof(documentLoader));
        _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Query the RAG system with a user question
    /// </summary>
    public async Task<RAGResponse> QueryAsync(RAGRequest request)
    {
        try
        {
            ValidateRequest(request);
            _logger.LogInformation("Processing RAG query: {Query}", request.Query);

            // Generate embedding for the query
            var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(request.Query);

            // Search for relevant documents
            var retrievedVectorDocs = await _vectorStore.SearchAsync(
                queryEmbedding,
                request.TopK,
                request.SimilarityThreshold);

            if (retrievedVectorDocs.Length == 0)
            {
                _logger.LogWarning("No relevant documents found for query: {Query}", request.Query);
                return new RAGResponse
                {
                    Query = request.Query,
                    Answer = "No relevant documents found in the knowledge base.",
                    RetrievedDocuments = Array.Empty<RetrievedDocument>()
                };
            }

            // Build context from retrieved documents
            var context = string.Join("\n\n---\n\n", 
                retrievedVectorDocs.Select(d => $"[{d.DocumentTitle}]\n{d.Content}"));

            // Generate answer using Semantic Kernel with configured LLM
            var answer = await GenerateAnswerAsync(request.Query, context);

            // Map vector documents to response DTOs (similarity already calculated by vector store)
            var retrievedDocuments = retrievedVectorDocs
                .Select(d => new RetrievedDocument
                {
                    DocumentId = d.DocumentId,
                    Title = d.DocumentTitle,
                    Content = d.Content,
                    SimilarityScore = _embeddingService.CalculateSimilarity(queryEmbedding, d.Embedding)
                })
                .ToArray();

            var response = new RAGResponse
            {
                Query = request.Query,
                Answer = answer,
                RetrievedDocuments = retrievedDocuments,
                GeneratedAt = DateTime.UtcNow
            };

            _logger.LogInformation("RAG query completed successfully with {Count} retrieved documents", 
                retrievedDocuments.Length);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing RAG query");
            throw;
        }
    }

    /// <summary>
    /// Ingest documents into the RAG system using batch embedding
    /// </summary>
    public async Task IngestDocumentsAsync(Document[] documents)
    {
        if (documents == null || documents.Length == 0)
            throw new ArgumentException("Documents cannot be empty", nameof(documents));

        try
        {
            _logger.LogInformation("Ingesting {Count} documents", documents.Length);

            var vectorDocuments = new List<VectorDocument>();
            var chunksToEmbed = new List<(string content, string docId, string docTitle)>();

            // Step 1: Split all documents into chunks
            foreach (var doc in documents)
            {
                var chunkedDocs = _documentLoader.SplitIntoChunks(doc, DefaultChunkSize, DefaultChunkOverlap);
                
                foreach (var chunk in chunkedDocs[0].Chunks)
                {
                    chunksToEmbed.Add((chunk, doc.Id, doc.Title));
                }
            }

            _logger.LogInformation("Split documents into {ChunkCount} chunks", chunksToEmbed.Count);

            // Step 2: Generate embeddings in batch for better performance
            if (chunksToEmbed.Count > 0)
            {
                var chunkContents = chunksToEmbed.Select(c => c.content).ToArray();
                var embeddings = await _embeddingService.GenerateEmbeddingsAsync(chunkContents);

                // Step 3: Create vector documents from chunks and embeddings
                for (int i = 0; i < chunksToEmbed.Count; i++)
                {
                    vectorDocuments.Add(new VectorDocument
                    {
                        Id = $"{chunksToEmbed[i].docId}_{Guid.NewGuid()}",
                        Content = chunksToEmbed[i].content,
                        Embedding = embeddings[i],
                        DocumentId = chunksToEmbed[i].docId,
                        DocumentTitle = chunksToEmbed[i].docTitle
                    });
                }

                // Step 4: Add to vector store
                await _vectorStore.AddBatchAsync(vectorDocuments.ToArray());
                _logger.LogInformation("Successfully ingested {Count} vector documents", vectorDocuments.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ingesting documents");
            throw;
        }
    }

    /// <summary>
    /// Ingest documents from file paths
    /// </summary>
    public async Task IngestFromFilePathsAsync(string[] filePaths)
    {
        if (filePaths == null || filePaths.Length == 0)
            throw new ArgumentException("File paths cannot be empty", nameof(filePaths));

        try
        {
            _logger.LogInformation("Loading documents from {Count} file paths", filePaths.Length);
            var documents = await _documentLoader.LoadBatchAsync(filePaths);
            
            if (documents.Length == 0)
            {
                _logger.LogWarning("No documents were successfully loaded from file paths");
                return;
            }

            await IngestDocumentsAsync(documents);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ingesting documents from file paths");
            throw;
        }
    }

    /// <summary>
    /// Generate an answer using the configured LLM with retrieved context
    /// </summary>
    private async Task<string> GenerateAnswerAsync(string query, string context)
    {
        try
        {
            var chatService = _kernel.GetRequiredService<IChatCompletionService>();

            var systemPrompt = @"You are a helpful assistant that answers questions based on provided context.
Use the provided context to answer the user's question accurately and concisely.
If the context doesn't contain relevant information, say so clearly.
Always cite which documents you're referencing in your answer.";

            var messages = new ChatHistory();
            messages.AddSystemMessage(systemPrompt);
            messages.AddUserMessage(
                $@"Context:
{context}

Question: {query}

Please answer the question based on the provided context.");

            var result = await chatService.GetChatMessageContentAsync(messages);
            return result.Content ?? "Unable to generate an answer.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating answer using LLM");
            return $"Error generating answer: {ex.Message}";
        }
    }

    /// <summary>
    /// Validate incoming RAG request
    /// </summary>
    private static void ValidateRequest(RAGRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Query))
            throw new ArgumentException("Query cannot be empty", nameof(request.Query));

        if (request.TopK <= 0)
            throw new ArgumentException("TopK must be greater than 0", nameof(request.TopK));

        if (request.SimilarityThreshold < 0 || request.SimilarityThreshold > 1)
            throw new ArgumentException("SimilarityThreshold must be between 0 and 1", nameof(request.SimilarityThreshold));
    }
}
