namespace MCP_ServerDemo.RAG.Services;

using MCP_ServerDemo.RAG.Models;
using System.Text;
using System.Text.RegularExpressions;

public class DocumentLoader : IDocumentLoader
{
    private readonly ILogger<DocumentLoader> _logger;

    public DocumentLoader(ILogger<DocumentLoader> logger)
    {
        _logger = logger;
    }

    public async Task<Document> LoadAsync(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"File not found: {filePath}");

            var extension = Path.GetExtension(filePath).ToLower();
            string content = extension switch
            {
                ".txt" => await File.ReadAllTextAsync(filePath),
                ".md" => await File.ReadAllTextAsync(filePath),
                ".pdf" => await LoadPdfAsync(filePath),
                _ => throw new NotSupportedException($"File type {extension} is not supported")
            };

            var document = new Document
            {
                Title = Path.GetFileNameWithoutExtension(filePath),
                Content = content,
                FilePath = filePath
            };

            _logger.LogInformation("Loaded document: {Title} ({Size} bytes)", document.Title, content.Length);
            return document;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading document from {FilePath}", filePath);
            throw;
        }
    }

    public async Task<Document[]> LoadBatchAsync(string[] filePaths)
    {
        var documents = new List<Document>();
        foreach (var filePath in filePaths)
        {
            try
            {
                documents.Add(await LoadAsync(filePath));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load {FilePath}, skipping", filePath);
            }
        }
        return documents.ToArray();
    }

    public Document[] SplitIntoChunks(Document document, int chunkSize = 1000, int chunkOverlap = 100)
    {
        var chunks = new List<string>();
        var content = document.Content;
        var sentences = Regex.Split(content, @"(?<=[.!?])\s+");

        var currentChunk = new StringBuilder();
        var currentLength = 0;

        foreach (var sentence in sentences)
        {
            var sentenceLength = sentence.Length + 1;

            if (currentLength + sentenceLength > chunkSize && currentLength > 0)
            {
                chunks.Add(currentChunk.ToString().Trim());

                // Add overlap
                var overlapSentences = string.Join(" ", sentences
                    .TakeLast(sentences.Length - sentences.ToList().IndexOf(sentence))
                    .Take((int)Math.Ceiling((double)chunkOverlap / 50)));

                currentChunk = new StringBuilder(overlapSentences);
                currentLength = overlapSentences.Length;
            }

            currentChunk.Append(sentence).Append(" ");
            currentLength += sentenceLength;
        }

        if (currentChunk.Length > 0)
            chunks.Add(currentChunk.ToString().Trim());

        document.Chunks = chunks.ToArray();
        _logger.LogInformation("Split document {Title} into {ChunkCount} chunks", document.Title, chunks.Count);

        return new[] { document };
    }

    private async Task<string> LoadPdfAsync(string filePath)
    {
        // Placeholder for PDF loading - would need a PDF library like iTextSharp
        _logger.LogWarning("PDF loading not fully implemented. Install a PDF library like iTextSharp.");
        return await File.ReadAllTextAsync(filePath);
    }
}
