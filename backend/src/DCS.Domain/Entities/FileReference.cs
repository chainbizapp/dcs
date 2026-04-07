using DCS.Domain.Enums;

namespace DCS.Domain.Entities;

public class FileReference
{
    public Guid Id { get; private set; }
    public Guid VersionId { get; private set; }
    public StorageProvider StorageProvider { get; private set; }
    public string ObjectKey { get; private set; } = default!;
    public string FileName { get; private set; } = default!;
    public long FileSizeBytes { get; private set; }
    public string MimeType { get; private set; } = default!;
    public string ChecksumSha256 { get; private set; } = default!;
    public FileRole Role { get; private set; }
    public Guid UploadedBy { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }

    public DocumentVersion Version { get; private set; } = default!;

    private FileReference() { }

    public static FileReference Create(
        Guid versionId,
        StorageProvider provider,
        string objectKey,
        string fileName,
        long fileSizeBytes,
        string mimeType,
        string checksumSha256,
        Guid uploadedBy,
        FileRole role = FileRole.Source)
    {
        return new FileReference
        {
            Id              = Guid.NewGuid(),
            VersionId       = versionId,
            StorageProvider = provider,
            ObjectKey       = objectKey,
            FileName        = fileName,
            FileSizeBytes   = fileSizeBytes,
            MimeType        = mimeType,
            ChecksumSha256  = checksumSha256,
            Role            = role,
            UploadedBy      = uploadedBy,
            UploadedAt      = DateTimeOffset.UtcNow,
        };
    }
}
