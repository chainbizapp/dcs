using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Exceptions;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Commands.UploadVersion;

public class UploadVersionCommandHandler : IRequestHandler<UploadVersionCommand, DocumentVersionDto>
{
    private readonly IDocumentRepository        _documents;
    private readonly IDocumentVersionRepository _versions;
    private readonly IFileReferenceRepository   _fileRefs;
    private readonly IFileStorageProvider       _storage;
    private readonly ICurrentUserService        _currentUser;
    private readonly IUserRepository            _users;
    private readonly IUnitOfWork                _uow;

    public UploadVersionCommandHandler(
        IDocumentRepository documents,
        IDocumentVersionRepository versions,
        IFileReferenceRepository fileRefs,
        IFileStorageProvider storage,
        ICurrentUserService currentUser,
        IUserRepository users,
        IUnitOfWork uow)
    {
        _documents   = documents;
        _versions    = versions;
        _fileRefs    = fileRefs;
        _storage     = storage;
        _currentUser = currentUser;
        _users       = users;
        _uow         = uow;
    }

    public async Task<DocumentVersionDto> Handle(UploadVersionCommand request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct)
                       ?? throw new NotFoundException("Document", request.DocumentId);

        // FR-009a: block if any version is currently InReview
        if (await _documents.HasVersionInReviewAsync(request.DocumentId, ct))
            throw new VersionInReviewException(request.DocumentId);

        var userId  = _currentUser.UserId;
        var isMajor = request.VersionType.Equals("major", StringComparison.OrdinalIgnoreCase);
        var (major, minor) = await _versions.GetNextVersionNumberAsync(request.DocumentId, isMajor, ct);

        // Upload to storage first — if this fails nothing is persisted
        var uploadResult = await _storage.UploadAsync(
            request.FileContent, request.FileName, request.ContentType, document.DocumentCode, ct);

        // Persist version + file reference atomically
        var version = DocumentVersion.Create(request.DocumentId, major, minor, request.ChangeSummary, userId);
        await _versions.AddAsync(version, ct);

        var fileRef = FileReference.Create(
            version.Id,
            uploadResult.StorageProvider,
            uploadResult.ObjectKey,
            uploadResult.FileName,
            uploadResult.FileSizeBytes,
            uploadResult.MimeType,
            uploadResult.ChecksumSha256,
            userId,
            FileRole.Source);

        await _fileRefs.AddAsync(fileRef, ct);
        
        // Handle optional PDF review copy if provided
        if (request.PdfFileContent is not null && !string.IsNullOrEmpty(request.PdfFileName))
        {
            var pdfResult = await _storage.UploadAsync(
                request.PdfFileContent, 
                request.PdfFileName, 
                request.PdfContentType ?? "application/pdf", 
                document.DocumentCode,
                ct);

            var pdfRef = FileReference.Create(
                version.Id,
                pdfResult.StorageProvider,
                pdfResult.ObjectKey,
                pdfResult.FileName,
                pdfResult.FileSizeBytes,
                pdfResult.MimeType,
                pdfResult.ChecksumSha256,
                userId,
                FileRole.ReviewCopy);

            await _fileRefs.AddAsync(pdfRef, ct);
        }

        await _uow.SaveChangesAsync(ct);

        var creator = await _users.GetByIdAsync(userId, ct);

        // Reload the version with file references so the DTO is complete
        var savedVersion = await _versions.GetByIdAsync(version.Id, ct) ?? version;
        return DocumentMapper.ToVersionDto(savedVersion, creator?.DisplayName ?? string.Empty, document.DocumentCode, document.Title);
    }
}
