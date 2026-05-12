namespace MCP_ServerDemo.RAG.Services;

using MCP_ServerDemo.RAG.Models;

public interface IDocumentLoader
{
    Task<Document> LoadAsync(string filePath);
    Task<Document[]> LoadBatchAsync(string[] filePaths);
    Document[] SplitIntoChunks(Document document, int chunkSize = 1000, int chunkOverlap = 100);
}
