using DCS.Api.Authorization;
using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.Commands.UploadVersion;
using DCS.Application.Documents.Queries.GetVersions;
using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

namespace DCS.Api.Controllers;

[ApiController]
[Route("api/v1/documents/{documentId:guid}/versions")]
[Authorize]
[Produces("application/json")]
public class VersionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public VersionsController(IMediator mediator) => _mediator = mediator;

    private static readonly Dictionary<string, int> ConfidentialityOrder = new(StringComparer.OrdinalIgnoreCase)
    {
        ["public"]       = 0,
        ["internal"]     = 1,
        ["confidential"] = 2,
        ["restricted"]   = 3,
    };

    private static bool HasDocumentAccess(string docLevel, IReadOnlyList<string> permissions)
    {
        if (permissions.Contains("admin:all", StringComparer.OrdinalIgnoreCase)) return true;

        var callerMax = permissions.Contains("read:restricted",   StringComparer.OrdinalIgnoreCase) ? "restricted"   :
                        permissions.Contains("read:confidential", StringComparer.OrdinalIgnoreCase) ? "confidential" :
                        permissions.Contains("read:internal",     StringComparer.OrdinalIgnoreCase) ? "internal"     :
                        "public";

        return ConfidentialityOrder.GetValueOrDefault(callerMax, 0) >=
               ConfidentialityOrder.GetValueOrDefault(docLevel, 0);
    }

    /// <summary>POST .../versions — upload a new file version (multipart/form-data).</summary>
    [HttpPost]
    [Authorize(Policy = Policies.CanUploadVersion)]
    [RequestSizeLimit(100 * 1024 * 1024)] // 100 MB
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Upload(
        Guid documentId,
        IFormFile file,
        [FromForm] string versionType,
        [FromForm] string? changeSummary,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "File is required." });

        try
        {
            await using var stream = file.OpenReadStream();

            var command = new UploadVersionCommand(
                documentId,
                stream,
                file.FileName,
                file.ContentType,
                versionType,
                changeSummary);

            var version = await _mediator.Send(command, ct);
            return CreatedAtAction(nameof(GetById), new { documentId, versionId = version.Id }, version);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (DCS.Domain.Exceptions.VersionInReviewException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>GET .../versions — list all versions (newest first).</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(Guid documentId, CancellationToken ct)
    {
        try
        {
            var versions = await _mediator.Send(new GetVersionsQuery(documentId), ct);
            return Ok(new { items = versions, totalCount = versions.Count });
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>GET .../versions/{versionId} — single version detail.</summary>
    [HttpGet("{versionId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid documentId, Guid versionId, CancellationToken ct)
    {
        var version = await _mediator.Send(new GetVersionByIdQuery(documentId, versionId), ct);
        return version is null ? NotFound() : Ok(version);
    }

    /// <summary>GET .../versions/{versionId}/download — 302 redirect to pre-signed URL.</summary>
    [HttpGet("{versionId:guid}/download")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Download(
        Guid documentId,
        Guid versionId,
        [FromServices] IDocumentVersionRepository versionRepo,
        [FromServices] IFileReferenceRepository   fileRefRepo,
        [FromServices] IFileStorageProvider       storage,
        [FromServices] IAuditLogRepository        auditLog,
        [FromServices] ICurrentUserService        currentUser,
        [FromServices] IUnitOfWork                uow,
        CancellationToken ct)
    {
        var version = await versionRepo.GetByIdAsync(versionId, ct);
        if (version is null || version.DocumentId != documentId)
            return NotFound();

        // ── T055: Confidentiality access check before issuing pre-signed URL ──
        var document = await HttpContext.RequestServices
            .GetRequiredService<DCS.Domain.Interfaces.Repositories.IDocumentRepository>()
            .GetByIdAsync(documentId, ct);

        if (document is null)
            return NotFound();

        var userPermissions = await HttpContext.RequestServices
            .GetRequiredService<IUserRepository>()
            .GetUserPermissionsAsync(currentUser.UserId, ct);

        if (!HasDocumentAccess(document.ConfidentialityLevel, userPermissions))
        {
            // Log the denied attempt for security monitoring (NFR-S-003)
            var deniedEntry = AuditLogEntry.Create(
                currentUser.UserId,
                currentUser.DisplayName,
                "FILE_DOWNLOAD_DENIED",
                "DocumentVersion",
                versionId,
                null,
                $"{{\"reason\":\"confidentiality_level\",\"required\":\"{document.ConfidentialityLevel}\"}}",
                currentUser.CorrelationId,
                currentUser.IpAddress);
            await auditLog.AddAsync(deniedEntry, ct);
            await uow.SaveChangesAsync(ct);
            return Forbid();
        }

        var fileRef = await fileRefRepo.GetPrimaryForVersionAsync(versionId, ct);
        if (fileRef is null)
            return NotFound(new { error = "No file found for this version." });

        try
        {
            // Write audit log entry for successful download
            var entry = AuditLogEntry.Create(
                currentUser.UserId,
                currentUser.DisplayName,
                "FILE_DOWNLOADED",
                "DocumentVersion",
                versionId,
                null,
                null,
                currentUser.CorrelationId,
                currentUser.IpAddress);

            await auditLog.AddAsync(entry, ct);
            await uow.SaveChangesAsync(ct);

            var url = await storage.GetPresignedUrlAsync(fileRef.ObjectKey, TimeSpan.FromMinutes(15), ct);
            return Redirect(url);
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { error = "Storage provider is unavailable. Please try again later." });
        }
    }
}
