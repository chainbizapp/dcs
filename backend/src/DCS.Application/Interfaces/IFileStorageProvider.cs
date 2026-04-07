namespace DCS.Application.Interfaces;

public record FileUploadResult(
    string ObjectKey,
    string FileName,
    long FileSizeBytes,
    string MimeType,
    string ChecksumSha256,
    DCS.Domain.Enums.StorageProvider StorageProvider);

public interface IFileStorageProvider
{
    Task<FileUploadResult> UploadAsync(Stream content, string fileName, string contentType, string? prefix = null, CancellationToken ct = default);
    Task<Stream> DownloadAsync(string objectKey, CancellationToken ct = default);
    Task DeleteAsync(string objectKey, CancellationToken ct = default);
    Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiry, CancellationToken ct = default);
    Task MoveToArchiveAsync(string objectKey, CancellationToken ct = default);
}
