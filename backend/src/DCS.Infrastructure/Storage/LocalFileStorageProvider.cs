using System.Security.Cryptography;
using DCS.Application.Interfaces;
using DCS.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DCS.Infrastructure.Storage;

/// <summary>
/// A file storage provider that saves files to the local file system.
/// Intended for local development and testing without AWS/SharePoint.
/// </summary>
public class LocalFileStorageProvider : IFileStorageProvider
{
    private readonly string _storagePath;
    private readonly string _localBaseUrl;
    private readonly ILogger<LocalFileStorageProvider> _log;

    public LocalFileStorageProvider(IConfiguration configuration, ILogger<LocalFileStorageProvider> log)
    {
        _log = log;
        _localBaseUrl = configuration["Storage:LocalBaseUrl"] ?? "http://127.0.0.1:5100";
        // Save files to a folder named "temp_storage" in the root of the project
        _storagePath = Path.Combine(Directory.GetCurrentDirectory(), "temp_storage");
        
        if (!Directory.Exists(_storagePath))
        {
            Directory.CreateDirectory(_storagePath);
            _log.LogInformation("Created local storage directory at: {Path}", _storagePath);
        }
    }

    public async Task<FileUploadResult> UploadAsync(Stream content, string fileName, string contentType, string? prefix = null, CancellationToken ct = default)
    {
        // Use prefix (docId) if provided to make files more identifiable
        var objectKey = !string.IsNullOrEmpty(prefix) 
            ? $"{prefix}_{fileName}" 
            : $"{Guid.NewGuid()}{Path.GetExtension(fileName)}";
            
        var fullPath = Path.Combine(_storagePath, objectKey);

        // Calculate checksum while uploading if possible, or after
        using var sha256 = SHA256.Create();
        
        using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true))
        {
            await content.CopyToAsync(fileStream, ct);
        }

        // Calculate hash from the saved file to ensure consistency
        byte[] hash;
        using (var readStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true))
        {
            hash = await sha256.ComputeHashAsync(readStream, ct);
        }
        var checksum = Convert.ToHexString(hash).ToLowerInvariant();

        var fileInfo = new FileInfo(fullPath);
        _log.LogInformation("Uploaded file to local storage: {ObjectKey}", objectKey);

        return new FileUploadResult(
            objectKey,
            fileName,
            fileInfo.Length,
            contentType,
            checksum,
            StorageProvider.Local);
    }

    public Task<Stream> DownloadAsync(string objectKey, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_storagePath, objectKey);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("File not found in local storage", objectKey);
        }

        return Task.FromResult<Stream>(new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read));
    }

    public Task DeleteAsync(string objectKey, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_storagePath, objectKey);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            _log.LogInformation("Deleted file from local storage: {ObjectKey}", objectKey);
        }
        return Task.CompletedTask;
    }

    public Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiry, CancellationToken ct = default)
    {
        // Return an absolute URL so it works in both redirects (Location header) and iframe src.
        // Percent-encode the key so Thai/non-ASCII filenames are safe in HTTP headers.
        var encodedKey = Uri.EscapeDataString(objectKey);
        return Task.FromResult($"{_localBaseUrl}/api/v1/storage/local/{encodedKey}");
    }

    public Task MoveToArchiveAsync(string objectKey, CancellationToken ct = default)
    {
        _log.LogInformation("Mock archiving for local storage: {ObjectKey}", objectKey);
        return Task.CompletedTask;
    }
}
