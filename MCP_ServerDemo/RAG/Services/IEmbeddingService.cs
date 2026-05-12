namespace MCP_ServerDemo.RAG.Services;

public interface IEmbeddingService
{
    Task<float[]> GenerateEmbeddingAsync(string text);
    Task<float[][]> GenerateEmbeddingsAsync(string[] texts);
    float CalculateSimilarity(float[] embedding1, float[] embedding2);
}
