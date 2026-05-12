namespace MCP_ServerDemo.RAG.Models;

public class RAGRequest
{
    public string Query { get; set; } = string.Empty;
    public int TopK { get; set; } = 5;
    public float SimilarityThreshold { get; set; } = 0.5f;
}
