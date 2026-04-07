using DCS.Application.Interfaces;
using DCS.Domain.Enums;

namespace DCS.Integration.Tests.Infrastructure;

/// <summary>
/// In-memory file storage stub for integration tests.
/// Stores file contents in a dictionary; never touches the file system or cloud providers.
/// </summary>
public class StubFileStorageProvider : IFileStorageProvider
{
    private readonly Dictionary<string, (byte[] Data, string FileName, string ContentType)> _store = new();

    public Task<FileUploadResult> UploadAsync(Stream content, string fileName, string contentType, string? prefix = null, CancellationToken ct = default)
    {
        var key = $"stub/{Guid.NewGuid()}/{fileName}";
        using var ms = new MemoryStream();
        content.CopyTo(ms);
        _store[key] = (ms.ToArray(), fileName, contentType);

        // Compute a deterministic fake checksum
        var checksum = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(ms.ToArray()));

        var result = new FileUploadResult(
            ObjectKey:       key,
            FileName:        fileName,
            FileSizeBytes:   ms.Length,
            MimeType:        contentType,
            ChecksumSha256:  checksum,
            StorageProvider: StorageProvider.Local);

        return Task.FromResult(result);
    }

    public Task<Stream> DownloadAsync(string objectKey, CancellationToken ct = default)
    {
        if (!_store.TryGetValue(objectKey, out var entry))
            throw new FileNotFoundException($"Stub storage: key not found: {objectKey}");

        Stream stream = new MemoryStream(entry.Data);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string objectKey, CancellationToken ct = default)
    {
        _store.Remove(objectKey);
        return Task.CompletedTask;
    }

    public Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiry, CancellationToken ct = default)
        => Task.FromResult($"https://stub-storage/{objectKey}?expiry={expiry.TotalMinutes}m");

    public Task MoveToArchiveAsync(string objectKey, CancellationToken ct = default)
        => Task.CompletedTask;
}
