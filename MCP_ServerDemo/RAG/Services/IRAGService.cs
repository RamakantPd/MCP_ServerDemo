namespace MCP_ServerDemo.RAG.Services;

using MCP_ServerDemo.RAG.Models;

public interface IRAGService
{
    Task<RAGResponse> QueryAsync(RAGRequest request);
    Task IngestDocumentsAsync(Document[] documents);
    Task IngestFromFilePathsAsync(string[] filePaths);
}
