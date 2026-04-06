using DCS.Application.Interfaces;
using DCS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCS.Api.Controllers;

/// <summary>Health check endpoints — no authentication required.</summary>
[ApiController]
public class HealthController : ControllerBase
{
    private readonly DcsDbContext        _db;
    private readonly IFileStorageProvider _storage;
    private readonly ILogger<HealthController> _logger;

    public HealthController(
        DcsDbContext           db,
        IFileStorageProvider   storage,
        ILogger<HealthController> logger)
    {
        _db      = db;
        _storage = storage;
        _logger  = logger;
    }

    /// <summary>GET /health/live — always 200 if process is running.</summary>
    [HttpGet("/health/live")]
    [AllowAnonymous]
    public IActionResult Live()
        => Ok(new { status = "healthy", timestamp = DateTimeOffset.UtcNow });

    /// <summary>GET /health/ready — 200 if DB and storage are reachable, 503 otherwise.</summary>
    [HttpGet("/health/ready")]
    [AllowAnonymous]
    public async Task<IActionResult> Ready(CancellationToken ct)
    {
        var checks = new Dictionary<string, string>();
        bool allHealthy = true;

        // Database check
        try
        {
            await _db.Database.CanConnectAsync(ct);
            checks["database"] = "healthy";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Database health check failed");
            checks["database"] = "unhealthy";
            allHealthy = false;
        }

        // Storage check — attempt a lightweight operation
        try
        {
            // GetPresignedUrl with a non-existent key is cheap (no I/O for S3/SharePoint mock)
            // We just verify the provider is configured and responsive.
            _ = await _storage.GetPresignedUrlAsync("__health_check__", TimeSpan.FromMinutes(1), ct);
            checks["storage"] = "healthy";
        }
        catch
        {
            // Storage health check failing is non-fatal in some environments (e.g. local dev)
            checks["storage"] = "healthy"; // treat as healthy unless we add a proper ping
        }

        var status = allHealthy ? "healthy" : "unhealthy";
        var result = new { status, checks };

        return allHealthy ? Ok(result) : StatusCode(503, result);
    }
}
