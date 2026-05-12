# Post-Optimization Validation Checklist

## Before Building

- [ ] **Verify .NET version**: Ensure you have .NET 10.0 or compatible
  ```bash
  dotnet --version
  ```

- [ ] **Check NuGet packages** are properly configured
  - Main packages: Semantic Kernel, Azure OpenAI connectors, MCP
  - See `MCP_ServerDemo.csproj` for current versions

- [ ] **Review appsettings.json**
  - CORS origins configured for your environment
  - Azure OpenAI credentials (if using Azure)
  - Ollama endpoint correct (if using local LLM)

---

## Build & Dependencies

- [ ] **Restore NuGet packages**
  ```bash
  dotnet restore
  ```

- [ ] **Build the project**
  ```bash
  dotnet build
  ```

- [ ] **Check for build warnings**
  - Review any warnings in output
  - Verify no obsolete patterns are used

---

## Configuration Validation

### CORS Origins
- [ ] Check `appsettings.json` has your origins
- [ ] Add development origin if testing locally
- [ ] Update for production URLs

### Azure OpenAI (if using)
- [ ] Endpoint set correctly (ends with `/`)
- [ ] API Key populated
- [ ] Deployment names match Azure resource

### Ollama (if using local LLM)
- [ ] Service running: `ollama serve`
- [ ] Endpoint accessible: `http://localhost:11434`
- [ ] Model pulled: `ollama pull mistral`

---

## Runtime Tests

### 1. API Startup
- [ ] Run application
  ```bash
  dotnet run
  ```

- [ ] Verify startup messages
  - No exceptions in console
  - Swagger UI accessible at `http://localhost:5000`

### 2. Swagger Documentation
- [ ] Navigate to `http://localhost:5000`
- [ ] Verify RAG endpoints appear
- [ ] Check weather forecast controller present
- [ ] All controllers listed

### 3. MCP Tools Test
- [ ] POST to `/api/userrequest/query`
  ```bash
  curl -X POST http://localhost:5000/api/userrequest/query \
    -H "Content-Type: application/json" \
    -d '{"prompt":"What time is it?"}'
  ```
- [ ] Expect time response
- [ ] Check logs for tool execution

### 4. Weather API Test
- [ ] POST to `/api/userrequest/query` with weather keyword
  ```bash
  curl -X POST http://localhost:5000/api/userrequest/query \
    -H "Content-Type: application/json" \
    -d '{"prompt":"Get weather forecast"}'
  ```
- [ ] Should call GetWeatherForecast tool
- [ ] Returns forecast data

### 5. RAG System Test
- [ ] Ingest sample documents
  ```bash
  curl -X POST http://localhost:5000/api/rag/ingest-files \
    -H "Content-Type: application/json" \
    -d '["./sample_documents/sample.txt"]'
  ```
- [ ] Verify success response
- [ ] Check logs for embedding generation

- [ ] Query RAG system
  ```bash
  curl -X POST http://localhost:5000/api/rag/query \
    -H "Content-Type: application/json" \
    -d '{"query":"What is RAG?","topK":3}'
  ```
- [ ] Expect answer with retrieved documents
- [ ] Verify similarity scores present

---

## Logging Validation

Check console output for:

### Expected Log Patterns
- [ ] `Processing RAG query: {query}` - When query received
- [ ] `Executing {Tool} tool` - When tool invoked
- [ ] `Successfully ingested {count} documents` - After ingestion
- [ ] `RAG query completed successfully` - After query processed

### Warning Signs
- ❌ Connection timeout errors → Check Ollama/Azure endpoints
- ❌ Service not available → Verify DI registration
- ❌ CORS errors → Check appsettings origins
- ❌ Embedding generation failed → Verify Azure credentials

---

## Performance Validation

### Response Time Checks
- [ ] API endpoint responds in < 100ms (non-LLM calls)
- [ ] Tool routing completes in < 10ms
- [ ] Document ingestion reasonable (depends on size)
- [ ] Query generation timing acceptable

### Connection Pooling
- [ ] Make multiple requests to weather endpoint
- [ ] Second request should be faster (connection reused)
- [ ] Monitor memory usage (shouldn't grow)

### Batch Processing
- [ ] Ingest multiple documents
- [ ] Should be faster than sequential embedding
- [ ] Logs show batch count, not individual counts

---

## Code Quality Checks

### Build Validation
- [ ] No compiler errors
- [ ] No warnings (except approved ones)
- [ ] All references resolved

### Null Safety
- [ ] Nullable enabled in project file
- [ ] No null reference warnings
- [ ] Input validation present

### Async/Await Patterns
- [ ] No `.Result` or `.Wait()` blocking calls
- [ ] All async methods use `async Task`
- [ ] Proper ConfigureAwait usage

---

## Integration Tests

### Controller Input Validation
- [ ] Empty query rejected with 400
- [ ] Null documents rejected with 400
- [ ] Invalid file paths rejected with 400
- [ ] Similarity threshold > 1 rejected with 400

### Error Handling
- [ ] Invalid endpoint returns 404
- [ ] Server errors return 500
- [ ] Error messages are helpful
- [ ] Logging captures exceptions

### API Response Format
- [ ] RAG response includes Answer, RetrievedDocuments, GeneratedAt
- [ ] Tool response is valid JSON
- [ ] Error responses structured consistently

---

## Database/Storage

### Vector Store
- [ ] Documents persist in memory during session
- [ ] Search returns correct documents
- [ ] Similarity scores in valid range (0-1)
- [ ] Clearing works (if implemented)

### Document Chunks
- [ ] Large documents split correctly
- [ ] Chunk overlap working
- [ ] No data loss during splitting

---

## Security Checks

### Certificate Handling
- [ ] No unsafe certificate validation
- [ ] HTTPS redirected (production)
- [ ] Self-signed certs handled properly (dev)

### API Security
- [ ] Input sanitization in place
- [ ] Path traversal prevention
- [ ] CORS properly configured
- [ ] No sensitive data in logs

### Configuration
- [ ] API keys not in code
- [ ] Use appsettings for secrets
- [ ] Consider Key Vault for production

---

## Browser/Frontend Tests

### React App Integration
- [ ] React app can access API
- [ ] CORS headers present in responses
- [ ] No blocked requests in browser console
- [ ] API calls return expected data

### Swagger UI
- [ ] Opens without errors
- [ ] Can expand endpoint details
- [ ] Try it out feature works
- [ ] Responses display correctly

---

## Deployment Readiness

### Production Configuration
- [ ] Environment variables configured
- [ ] HTTPS enabled
- [ ] Certificate valid
- [ ] Logging configured for production
- [ ] No debug logging in release

### Resource Cleanup
- [ ] No memory leaks (sustained load test)
- [ ] Connections properly disposed
- [ ] Logging not too verbose
- [ ] Error handling graceful

---

## Rollback Plan

If issues occur:

1. **Build Failure**
   - Restore NuGet packages: `dotnet restore`
   - Clean build: `dotnet clean && dotnet build`

2. **Runtime Issues**
   - Check appsettings.json configuration
   - Verify all external services running
   - Check application logs

3. **API Errors**
   - Test individual endpoints with curl
   - Check middleware order in Program.cs
   - Verify service registration

---

## Final Checks

- [ ] All tests pass
- [ ] No uncommitted changes breaking functionality
- [ ] Documentation updated
- [ ] Changelog recorded
- [ ] Performance benchmarks documented

---

## Sign-Off

- [ ] Code review completed
- [ ] All checks passed
- [ ] Ready for deployment
- [ ] Stakeholders notified

**Date:** _______________  
**Checked By:** _______________

---

## Documentation References

- [OPTIMIZATION_SUMMARY.md](OPTIMIZATION_SUMMARY.md) - What changed and why
- [MIGRATION_GUIDE.md](MIGRATION_GUIDE.md) - How to work with new code
- [RAG/README.md](RAG/README.md) - RAG system documentation
- [QUICKSTART.md](QUICKSTART.md) - Quick start guide

---

## Support

For issues during validation:
1. Check the relevant documentation
2. Review application logs
3. Verify configuration
4. Test individual components
5. Consult MIGRATION_GUIDE.md for patterns

**Good luck! 🚀**
