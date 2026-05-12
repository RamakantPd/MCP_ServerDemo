# Integration Guide

## Integrating RAG with Existing Features

### With Decision Making Agent

You can integrate RAG with the existing `MappedAgent`:

```csharp
public class MappedAgent
{
    private readonly IRAGService _ragService;
    
    public async Task<string> RespondWithRAG(string userInput)
    {
        // Use RAG to get relevant context
        var ragRequest = new RAGRequest { Query = userInput };
        var ragResponse = await _ragService.QueryAsync(ragRequest);
        
        // Use response in decision making
        return ragResponse.Answer;
    }
}
```

### With MCP Tools

Add RAG as an MCP tool:

```csharp
[KernelFunction("query_knowledge_base")]
[Description("Query the knowledge base using RAG")]
public async Task<string> QueryKnowledgeBase(
    [Description("The query to search for")] string query)
{
    var request = new RAGRequest { Query = query };
    var response = await _ragService.QueryAsync(request);
    return response.Answer;
}
```

### With React UI

Add RAG endpoint to your React app:

```javascript
async function queryRAG(question) {
    const response = await fetch('http://localhost:5000/api/rag/query', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
            query: question,
            topK: 5,
            similarityThreshold: 0.5
        })
    });
    return await response.json();
}
```

## Document Ingestion Workflow

```
Documents → DocumentLoader → Chunks → Embeddings → VectorStore
     ↓
  .txt, .md, .pdf files are split into semantic chunks
     ↓
  Each chunk gets an embedding from Azure OpenAI
     ↓
  Embeddings are stored in memory for fast retrieval
```

## Query Execution Flow

```
User Query
     ↓
  Generate Query Embedding
     ↓
  Search Vector Store (Cosine Similarity)
     ↓
  Retrieve Top-K Documents
     ↓
  Build Context from Results
     ↓
  Send to Ollama LLM with Prompt
     ↓
  Return Answer + Sources
```
