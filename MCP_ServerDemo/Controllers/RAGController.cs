using Microsoft.AspNetCore.Mvc;
using MCP_ServerDemo.RAG.Models;
using MCP_ServerDemo.RAG.Services;

namespace MCP_ServerDemo.Controllers;

/// <summary>
/// REST API controller for RAG (Retrieval-Augmented Generation) system
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class RAGController : ControllerBase
{
    private readonly IRAGService _ragService;
    private readonly ILogger<RAGController> _logger;

    public RAGController(IRAGService ragService, ILogger<RAGController> logger)
    {
        _ragService = ragService ?? throw new ArgumentNullException(nameof(ragService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Query the RAG system with a user question
    /// </summary>
    [HttpPost("query")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<RAGResponse>> Query([FromBody] RAGRequest request)
    {
        try
        {
            if (request == null)
                return BadRequest(new { error = "Request body cannot be null" });

            if (string.IsNullOrWhiteSpace(request.Query))
                return BadRequest(new { error = "Query cannot be empty" });

            if (request.TopK <= 0)
                return BadRequest(new { error = "TopK must be greater than 0" });

            if (request.SimilarityThreshold < 0 || request.SimilarityThreshold > 1)
                return BadRequest(new { error = "SimilarityThreshold must be between 0 and 1" });

            _logger.LogInformation("Received RAG query: {Query}", request.Query);
            var response = await _ragService.QueryAsync(request);
            
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid RAG query request");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing RAG query");
            return StatusCode(500, new { 
                error = "Error processing query", 
                message = ex.Message 
            });
        }
    }

    /// <summary>
    /// Ingest documents into the RAG system
    /// </summary>
    [HttpPost("ingest")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> IngestDocuments([FromBody] Document[]? documents)
    {
        try
        {
            if (documents == null || documents.Length == 0)
                return BadRequest(new { error = "Documents array cannot be null or empty" });

            // Validate each document
            foreach (var doc in documents)
            {
                if (string.IsNullOrWhiteSpace(doc.Title))
                    return BadRequest(new { error = "Document title cannot be empty" });

                if (string.IsNullOrWhiteSpace(doc.Content))
                    return BadRequest(new { error = "Document content cannot be empty" });
            }

            _logger.LogInformation("Ingesting {Count} documents", documents.Length);
            await _ragService.IngestDocumentsAsync(documents);
            
            return Ok(new { 
                message = $"Successfully ingested {documents.Length} documents",
                count = documents.Length 
            });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid document ingestion request");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ingesting documents");
            return StatusCode(500, new { 
                error = "Error ingesting documents", 
                message = ex.Message 
            });
        }
    }

    /// <summary>
    /// Ingest documents from file paths
    /// </summary>
    [HttpPost("ingest-files")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> IngestFiles([FromBody] string[]? filePaths)
    {
        try
        {
            if (filePaths == null || filePaths.Length == 0)
                return BadRequest(new { error = "File paths array cannot be null or empty" });

            // Validate file paths
            foreach (var filePath in filePaths)
            {
                if (string.IsNullOrWhiteSpace(filePath))
                    return BadRequest(new { error = "File path cannot be empty" });

                if (!Path.Exists(filePath))
                    return BadRequest(new { error = $"File does not exist: {filePath}" });
            }

            _logger.LogInformation("Ingesting files from {Count} paths", filePaths.Length);
            await _ragService.IngestFromFilePathsAsync(filePaths);
            
            return Ok(new { 
                message = $"Successfully ingested {filePaths.Length} files",
                count = filePaths.Length 
            });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid file ingestion request");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ingesting files");
            return StatusCode(500, new { 
                error = "Error ingesting files", 
                message = ex.Message 
            });
        }
    }
}
