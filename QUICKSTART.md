# RAG Quick Start Guide

## 5-Minute Setup

### Step 1: Install Ollama (for local LLM)

1. Download from https://ollama.ai
2. Install and run
3. Open terminal and pull a model:
   ```bash
   ollama pull mistral
   ```
4. Keep Ollama running in the background

### Step 2: Configure Azure OpenAI

Edit `appsettings.json`:

```json
"AzureOpenAI": {
  "Endpoint": "https://YOUR-RESOURCE.openai.azure.com/",
  "ApiKey": "YOUR-API-KEY",
  "EmbeddingDeployment": "text-embedding-ada-002"
}
```

Get these from your Azure Portal → OpenAI Resource → Keys and Endpoint

### Step 3: Build and Run

```bash
cd MCP_ServerDemo
dotnet build
dotnet run
```

Server starts at `http://localhost:5000`

### Step 4: Ingest Sample Documents

```bash
curl -X POST http://localhost:5000/api/rag/ingest-files \
  -H "Content-Type: application/json" \
  -d '["./sample_documents/sample.txt"]'
```

### Step 5: Ask a Question

```bash
curl -X POST http://localhost:5000/api/rag/query \
  -H "Content-Type: application/json" \
  -d '{
    "query": "What is RAG?",
    "topK": 3
  }'
```

You should get a contextual answer based on your documents!

## Testing via Swagger

1. Navigate to `http://localhost:5000/swagger`
2. Find the RAG endpoints under `/api/rag`
3. Click "Try it out" to test endpoints interactively

## Troubleshooting

| Issue | Solution |
|-------|----------|
| Ollama connection error | Ensure `ollama serve` is running |
| Azure auth error | Check API key and endpoint in appsettings |
| Empty results | Confirm documents are ingested, lower similarity threshold |
| Port 5000 already in use | Change port in launchSettings.json |

## Next Steps

- [ ] Add more documents
- [ ] Integrate with MappedAgent
- [ ] Add RAG queries to MCP tools
- [ ] Customize chunking strategy
- [ ] Implement persistent vector store

See `README.md` and `INTEGRATION_GUIDE.md` for advanced usage.
