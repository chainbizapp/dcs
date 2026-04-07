using DCS.Api.Authorization;
using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.Commands.IngestExternalDocument;
using DCS.Application.Documents.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace DCS.Api.Controllers;

[ApiController]
[Route("api/v1/external")]
[Authorize(Policy = Policies.CanManageAdmin)]
[Produces("application/json")]
public class ExternalController : ControllerBase
{
    private readonly IMediator _mediator;

    public ExternalController(IMediator mediator) => _mediator = mediator;

    /// <summary>
    /// POST /api/v1/external/ingest
    /// Ingests a finished document from an external system.
    /// Expects multipart/form-data.
    /// </summary>
    [HttpPost("ingest")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Ingest([FromForm] IngestRequest request, CancellationToken ct)
    {
        if (request.File == null || request.File.Length == 0)
            return BadRequest(new { error = "File is required." });

        try
        {
            var metadata = string.IsNullOrWhiteSpace(request.MetadataJson)
                ? new Dictionary<string, string>()
                : JsonSerializer.Deserialize<Dictionary<string, string>>(request.MetadataJson) ?? new();

            using var stream = request.File.OpenReadStream();
            
            var command = new IngestExternalDocumentCommand(
                stream,
                request.File.FileName,
                request.File.ContentType,
                request.Title,
                request.CategoryId,
                request.DepartmentId,
                request.DocumentCode,
                request.ConfidentialityLevel,
                request.Tags ?? Array.Empty<string>(),
                metadata,
                request.RetentionMonths);

            var result = await _mediator.Send(command, ct);
            
            // We use a simple Ok() here since CreatedAtAction requires the GET endpoint to be in the same controller 
            // or we link to DocumentsController. For simplicity, we return Ok.
            return Ok(result);
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (JsonException)
        {
            return BadRequest(new { error = "Invalid MetadataJson format. Must be a JSON dictionary of strings." });
        }
    }
}

public class IngestRequest
{
    public IFormFile File { get; set; } = default!;
    public string Title { get; set; } = default!;
    public Guid CategoryId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DocumentCode { get; set; }
    public string? ConfidentialityLevel { get; set; }
    public string[]? Tags { get; set; }
    
    /// <summary>JSON string representing a Dictionary&lt;string, string&gt;</summary>
    public string? MetadataJson { get; set; }
    
    public int? RetentionMonths { get; set; }
}
