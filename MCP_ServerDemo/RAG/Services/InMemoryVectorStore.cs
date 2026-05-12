namespace MCP_ServerDemo.RAG.Services;

using MCP_ServerDemo.RAG.Models;

public class InMemoryVectorStore : IVectorStore
{
    private readonly List<VectorDocument> _documents = new();
    private readonly IEmbeddingService _embeddingService;
    private readonly ILogger<InMemoryVectorStore> _logger;

    public int Count => _documents.Count;

    public InMemoryVectorStore(IEmbeddingService embeddingService, ILogger<InMemoryVectorStore> logger)
    {
        _embeddingService = embeddingService;
        _logger = logger;
    }

    public Task AddAsync(VectorDocument document)
    {
        _documents.Add(document);
        _logger.LogInformation("Added document {DocumentId} to vector store", document.Id);
        return Task.CompletedTask;
    }

    public Task AddBatchAsync(VectorDocument[] documents)
    {
        _documents.AddRange(documents);
        _logger.LogInformation("Added {Count} documents to vector store", documents.Length);
        return Task.CompletedTask;
    }

    public Task<VectorDocument[]> SearchAsync(float[] queryEmbedding, int topK = 5, float similarityThreshold = 0.5f)
    {
        var results = _documents
            .Select(doc => new
            {
                Document = doc,
                Similarity = _embeddingService.CalculateSimilarity(queryEmbedding, doc.Embedding)
            })
            .Where(x => x.Similarity >= similarityThreshold)
            .OrderByDescending(x => x.Similarity)
            .Take(topK)
            .Select(x => x.Document)
            .ToArray();

        _logger.LogInformation("Search returned {Count} results", results.Length);
        return Task.FromResult(results);
    }

    public Task ClearAsync()
    {
        _documents.Clear();
        _logger.LogInformation("Vector store cleared");
        return Task.CompletedTask;
    }
}
