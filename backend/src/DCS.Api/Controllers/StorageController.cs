using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;

namespace DCS.Api.Controllers;

[ApiController]
[Route("api/v1/storage/local")]
public class StorageController : ControllerBase
{
    private readonly string _storagePath;
    private readonly ILogger<StorageController> _logger;

    public StorageController(ILogger<StorageController> logger)
    {
        _logger = logger;
        // Same path as in LocalFileStorageProvider
        _storagePath = Path.Combine(Directory.GetCurrentDirectory(), "temp_storage");
    }

    /// <summary>
    /// GET api/v1/storage/local/{fileName}
    /// Serves a file from the local temp_storage directory.
    /// In production, this should be handled by a real storage provider (S3/Azure).
    /// </summary>
    /// <summary>
    /// Serves a local file. Use ?dl=1 to force download (attachment); default is inline for preview.
    /// </summary>
    /// <summary>
    /// Serves a local file. ?dl=1 forces download (attachment); ?fn= overrides the download filename.
    /// </summary>
    [HttpGet("{fileName}")]
    [AllowAnonymous]
    public IActionResult GetFile(string fileName, [FromQuery] int dl = 0, [FromQuery] string? fn = null)
    {
        var decodedFileName = System.Net.WebUtility.UrlDecode(fileName);
        var filePath = Path.Combine(_storagePath, decodedFileName);

        if (!System.IO.File.Exists(filePath))
        {
            _logger.LogWarning("Local storage file not found: {FilePath}", filePath);
            return NotFound();
        }

        var provider = new FileExtensionContentTypeProvider();
        if (!provider.TryGetContentType(decodedFileName, out var contentType))
            contentType = "application/octet-stream";

        // Use caller-supplied filename (original name) if provided, otherwise fall back to objectKey name.
        var displayName  = !string.IsNullOrWhiteSpace(fn) ? Uri.UnescapeDataString(fn) : decodedFileName;
        var encodedName  = Uri.EscapeDataString(displayName);
        var disposition  = dl == 1 ? "attachment" : "inline";
        Response.Headers["Content-Disposition"] = $"{disposition}; filename*=UTF-8''{encodedName}";

        return PhysicalFile(filePath, contentType, enableRangeProcessing: true);
    }
}
