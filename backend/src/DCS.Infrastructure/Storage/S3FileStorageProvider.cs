using System.Security.Cryptography;
using Amazon.S3;
using Amazon.S3.Model;
using DCS.Application.Interfaces;
using DCS.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DCS.Infrastructure.Storage;

public class S3FileStorageProvider : IFileStorageProvider
{
    private readonly IAmazonS3 _s3;
    private readonly string    _bucketName;
    private readonly ILogger<S3FileStorageProvider> _log;

    public S3FileStorageProvider(IAmazonS3 s3, IConfiguration config, ILogger<S3FileStorageProvider> log)
    {
        _s3         = s3;
        _bucketName = config["Storage:S3:BucketName"]
                      ?? throw new InvalidOperationException("Storage:S3:BucketName is not configured.");
        _log = log;
    }

    public async Task<FileUploadResult> UploadAsync(Stream content, string fileName, string contentType, string? prefix = null, CancellationToken ct = default)
    {
        // Compute SHA-256 checksum while uploading
        using var sha256 = SHA256.Create();
        var checksumBytes = await sha256.ComputeHashAsync(content, ct);
        var checksum = Convert.ToHexString(checksumBytes).ToLowerInvariant();
        content.Position = 0;

        var objectKey = $"documents/{Guid.NewGuid():N}/{fileName}";

        var request = new PutObjectRequest
        {
            BucketName        = _bucketName,
            Key               = objectKey,
            InputStream       = content,
            ContentType       = contentType,
            ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256,
        };

        await _s3.PutObjectAsync(request, ct);
        _log.LogInformation("Uploaded file to S3: {ObjectKey}", objectKey);

        var fileSize = content.Length;

        return new FileUploadResult(objectKey, fileName, fileSize, contentType, checksum, StorageProvider.S3);
    }

    public async Task<Stream> DownloadAsync(string objectKey, CancellationToken ct = default)
    {
        var response = await _s3.GetObjectAsync(_bucketName, objectKey, ct);
        return response.ResponseStream;
    }

    public async Task DeleteAsync(string objectKey, CancellationToken ct = default)
    {
        await _s3.DeleteObjectAsync(_bucketName, objectKey, ct);
        _log.LogInformation("Deleted S3 object: {ObjectKey}", objectKey);
    }

    public async Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiry, CancellationToken ct = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _bucketName,
            Key        = objectKey,
            Expires    = DateTime.UtcNow.Add(expiry),
            Verb       = HttpVerb.GET,
        };

        return await Task.FromResult(_s3.GetPreSignedURL(request));
    }

    public async Task MoveToArchiveAsync(string objectKey, CancellationToken ct = default)
    {
        // Copy to archive prefix, then delete original
        var archiveKey = $"archive/{objectKey}";

        await _s3.CopyObjectAsync(new CopyObjectRequest
        {
            SourceBucket      = _bucketName,
            SourceKey         = objectKey,
            DestinationBucket = _bucketName,
            DestinationKey    = archiveKey,
            StorageClass      = S3StorageClass.Glacier,
        }, ct);

        await _s3.DeleteObjectAsync(_bucketName, objectKey, ct);
        _log.LogInformation("Archived S3 object: {ObjectKey} → {ArchiveKey}", objectKey, archiveKey);
    }
}
