# RAG Implementation Documentation

## Overview

This RAG (Retrieval-Augmented Generation) implementation provides document ingestion, semantic search, and LLM-powered question answering capabilities to your MCP_ServerDemo project.

## Architecture

### Components

1. **Document Loader** (`IDocumentLoader`)
   - Loads text, markdown, and PDF files
   - Splits documents into chunks for better semantic understanding
   - Supports configurable chunk size and overlap

2. **Embedding Service** (`IEmbeddingService`)
   - Generates embeddings using Azure OpenAI Text Embedding model
   - Calculates cosine similarity between embeddings
   - Supports batch operations for efficiency

3. **Vector Store** (`IVectorStore`)
   - In-memory vector database for storing embeddings
   - Performs similarity search with configurable thresholds
   - Scalable design (can be extended with persistent databases)

4. **RAG Service** (`IRAGService`)
   - Orchestrates document ingestion and querying
   - Retrieves relevant documents based on semantic similarity
   - Generates contextual answers using local Ollama LLM

5. **RAG Controller** (`RAGController`)
   - REST API endpoints for querying and ingesting documents

## Configuration

### Prerequisites

1. **Azure OpenAI** (for embeddings)
   - Azure OpenAI resource with text-embedding-ada-002 deployment
   - API key and endpoint

2. **Ollama** (for local LLM)
   - Install Ollama from https://ollama.ai
   - Pull a model: `ollama pull mistral` (or your preferred model)
   - Ensure Ollama is running on `http://localhost:11434`

### Setup

1. **Update Configuration**
   
   Edit `appsettings.json` or `appsettings.Development.json`:
   
   ```json
   {
     "AzureOpenAI": {
       "Endpoint": "https://your-resource.openai.azure.com/",
       "ApiKey": "your-api-key",
       "EmbeddingDeployment": "text-embedding-ada-002",
       "ChatDeployment": "gpt-4"
     },
     "Ollama": {
       "Endpoint": "http://localhost:11434",
       "Model": "mistral"
     }
   }
   ```

2. **Install NuGet Packages**
   ```bash
   dotnet restore
   ```

3. **Start Ollama** (if using local LLM)
   ```bash
   ollama serve
   ```

4. **Run the Application**
   ```bash
   dotnet run
   ```

## API Endpoints

### 1. Query Documents

**POST** `/api/rag/query`

Request:
```json
{
  "query": "What is the main topic?",
  "topK": 5,
  "similarityThreshold": 0.5
}
```

Response:
```json
{
  "query": "What is the main topic?",
  "answer": "Based on the documents, the main topic is...",
  "retrievedDocuments": [
    {
      "documentId": "doc-1",
      "title": "Document Title",
      "content": "Relevant excerpt...",
      "similarityScore": 0.87
    }
  ],
  "generatedAt": "2026-05-10T10:30:00Z"
}
```

### 2. Ingest Documents

**POST** `/api/rag/ingest`

Request:
```json
[
  {
    "title": "Document Title",
    "content": "Full document content here...",
    "filePath": "/path/to/file.txt"
  }
]
```

Response:
```json
{
  "message": "Successfully ingested 1 documents"
}
```

### 3. Ingest from File Paths

**POST** `/api/rag/ingest-files`

Request:
```json
[
  "/path/to/document1.txt",
  "/path/to/document2.md"
]
```

Response:
```json
{
  "message": "Successfully ingested 2 files"
}
```

## Usage Examples

### Example 1: Ingest Documents via API

```bash
curl -X POST http://localhost:5000/api/rag/ingest-files \
  -H "Content-Type: application/json" \
  -d '["./documents/help.txt", "./documents/guide.md"]'
```

### Example 2: Query the RAG System

```bash
curl -X POST http://localhost:5000/api/rag/query \
  -H "Content-Type: application/json" \
  -d '{
    "query": "How do I reset my password?",
    "topK": 3,
    "similarityThreshold": 0.5
  }'
```

### Example 3: Add Documents Programmatically

```csharp
var documents = new[]
{
    new Document
    {
        Title = "FAQ",
        Content = "Q: How to install? A: Download from...",
        FilePath = "faq.txt"
    }
};

await _ragService.IngestDocumentsAsync(documents);
```

## Advanced Configuration

### Vector Store Options

**In-Memory** (Current):
- Best for: Development, small knowledge bases
- No persistence across restarts

**To extend with Azure Cognitive Search:**
```csharp
public class AzureCognitiveSearchVectorStore : IVectorStore
{
    // Implement IVectorStore using Azure Search SDK
}
```

### Document Chunking

The default chunking strategy:
- **Chunk Size**: 1000 characters
- **Overlap**: 100 characters

Customize in `DocumentLoader.SplitIntoChunks()`:
```csharp
var chunks = documentLoader.SplitIntoChunks(doc, chunkSize: 2000, chunkOverlap: 200);
```

### Similarity Threshold

Adjust retrieval sensitivity:
- **0.3-0.5**: Broader retrieval, may include less relevant docs
- **0.5-0.7**: Balanced (default)
- **0.7+**: Strict, only highly relevant docs

## Troubleshooting

### Issue: "No relevant documents found"
- Ensure documents are ingested
- Lower `similarityThreshold` in the query
- Check that query relates to ingested content

### Issue: Ollama connection error
- Verify Ollama is running: `ollama serve`
- Check endpoint in config (default: `http://localhost:11434`)
- Try pulling a model: `ollama pull mistral`

### Issue: Azure OpenAI authentication fails
- Verify API key in configuration
- Check endpoint URL format (should include `/`)
- Ensure deployment names match your Azure resource

## Performance Optimization

1. **Batch Ingestion**: Use `IngestDocumentsAsync()` for multiple documents
2. **Adjust `topK`**: Reduce to 3-5 for faster responses
3. **Similarity Threshold**: Higher values reduce computation
4. **Chunk Size**: Larger chunks = fewer embeddings to store/search

## Security Considerations

1. Store Azure OpenAI keys in User Secrets or Azure Key Vault
2. Validate file paths to prevent directory traversal
3. Implement rate limiting on `/api/rag/query` endpoint
4. Log sensitive operations for audit trails

## Future Enhancements

- [ ] Persistent vector database (Cosmos DB, Pinecone)
- [ ] Advanced chunking strategies (semantic, hierarchical)
- [ ] Multi-language support
- [ ] Document metadata filtering
- [ ] Caching and request deduplication
- [ ] Streaming responses for large contexts
- [ ] Fine-tuning on domain-specific data

## Architecture Diagram

```
┌─────────────────────────────────────────┐
│       RAG API (RAGController)           │
│  - POST /api/rag/query                  │
│  - POST /api/rag/ingest                 │
│  - POST /api/rag/ingest-files           │
└────────────────┬────────────────────────┘
                 │
        ┌────────▼────────┐
        │   RAG Service   │
        │  - Query        │
        │  - Ingest       │
        └────────┬────────┘
                 │
    ┌────────────┼────────────┐
    │            │            │
┌───▼──┐ ┌──────▼──────┐ ┌──▼──────┐
│Embed │ │VectorStore  │ │Document │
│ding  │ │ (In-Memory) │ │ Loader  │
│Svc   │ │             │ │         │
└──┬───┘ └──────┬──────┘ └────┬────┘
   │           │              │
   │ ┌─────────▼─────────┐    │
   └─►│ Azure OpenAI API │    │
      │ (Embeddings)     │    │
      └──────────────────┘    │
                              │
                       ┌──────▼─────┐
                       │  File I/O  │
                       │ (.txt, .md)│
                       └────────────┘

LLM Generation:
        ┌──────────────────────┐
        │ Retrieved Docs + Query
        └──────────┬───────────┘
                   │
        ┌──────────▼──────────┐
        │  Ollama (Local LLM) │
        │   or Azure OpenAI   │
        └──────────┬──────────┘
                   │
        ┌──────────▼──────────┐
        │    Generated Answer │
        └────────────────────┘
```

## Support

For issues or questions about the RAG implementation, refer to:
- Semantic Kernel Docs: https://learn.microsoft.com/semantic-kernel
- Azure OpenAI: https://learn.microsoft.com/azure/cognitive-services/openai
- Ollama: https://ollama.ai/library
