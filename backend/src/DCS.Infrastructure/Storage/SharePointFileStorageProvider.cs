using System.Security.Cryptography;
using DCS.Application.Interfaces;
using DCS.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DCS.Infrastructure.Storage;

/// <summary>
/// Stub implementation of SharePoint storage. Full implementation requires
/// Microsoft.Graph or PnP.Framework SDK configuration via app registration.
/// Replace with full implementation when SharePoint integration is activated.
/// </summary>
public class SharePointFileStorageProvider : IFileStorageProvider
{
    private readonly IConfiguration _config;
    private readonly ILogger<SharePointFileStorageProvider> _log;

    public SharePointFileStorageProvider(IConfiguration config, ILogger<SharePointFileStorageProvider> log)
    {
        _config = config;
        _log    = log;
    }

    public async Task<FileUploadResult> UploadAsync(Stream content, string fileName, string contentType, string? prefix = null, CancellationToken ct = default)
    {
        // TODO: Implement using Microsoft.Graph DriveItem upload API
        // var siteUrl  = _config["Storage:SharePoint:SiteUrl"];
        // var libraryId = _config["Storage:SharePoint:LibraryId"];
        // Use Graph client to upload and get the item ID as object key

        _log.LogWarning("SharePoint storage provider is a stub — file will not be persisted.");

        using var sha256 = SHA256.Create();
        var hash    = await sha256.ComputeHashAsync(content, ct);
        var checksum = Convert.ToHexString(hash).ToLowerInvariant();
        var objectKey = $"sharepoint/stub/{Guid.NewGuid():N}/{fileName}";

        return new FileUploadResult(objectKey, fileName, content.Length, contentType, checksum, StorageProvider.SharePoint);
    }

    public Task<Stream> DownloadAsync(string objectKey, CancellationToken ct = default)
        => throw new NotImplementedException("SharePoint download not yet implemented.");

    public Task DeleteAsync(string objectKey, CancellationToken ct = default)
    {
        _log.LogWarning("SharePoint delete stub: {ObjectKey}", objectKey);
        return Task.CompletedTask;
    }

    public Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiry, CancellationToken ct = default)
        => throw new NotImplementedException("SharePoint pre-signed URL not yet implemented.");

    public Task MoveToArchiveAsync(string objectKey, CancellationToken ct = default)
    {
        _log.LogWarning("SharePoint archive stub: {ObjectKey}", objectKey);
        return Task.CompletedTask;
    }
}
