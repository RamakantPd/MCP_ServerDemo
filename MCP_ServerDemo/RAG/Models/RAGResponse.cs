namespace MCP_ServerDemo.RAG.Models;

public class RAGResponse
{
    public string Query { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public RetrievedDocument[] RetrievedDocuments { get; set; } = Array.Empty<RetrievedDocument>();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class RetrievedDocument
{
    public string DocumentId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public float SimilarityScore { get; set; }
}
