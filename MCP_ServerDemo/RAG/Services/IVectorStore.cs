namespace MCP_ServerDemo.RAG.Services;

using MCP_ServerDemo.RAG.Models;

public interface IVectorStore
{
    Task AddAsync(VectorDocument document);
    Task AddBatchAsync(VectorDocument[] documents);
    Task<VectorDocument[]> SearchAsync(float[] queryEmbedding, int topK = 5, float similarityThreshold = 0.5f);
    Task ClearAsync();
    int Count { get; }
}
