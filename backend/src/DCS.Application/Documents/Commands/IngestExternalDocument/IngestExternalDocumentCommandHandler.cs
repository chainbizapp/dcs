using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Interfaces.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DCS.Application.Documents.Commands.IngestExternalDocument;

public class IngestExternalDocumentCommandHandler : IRequestHandler<IngestExternalDocumentCommand, DocumentDto>
{
    private readonly IDocumentRepository        _documents;
    private readonly IDocumentCategoryRepository _categories;
    private readonly IDepartmentRepository      _departments;
    private readonly IDocumentSequenceRepository  _sequences;
    private readonly IDocumentVersionRepository _versions;
    private readonly IFileReferenceRepository    _fileRefs;
    private readonly IFileStorageProvider        _storage;
    private readonly ICurrentUserService         _currentUser;
    private readonly ILogger<IngestExternalDocumentCommandHandler> _log;
    private readonly IUnitOfWork                 _uow;

    public IngestExternalDocumentCommandHandler(
        IDocumentRepository documents,
        IDocumentCategoryRepository categories,
        IDepartmentRepository departments,
        IDocumentSequenceRepository sequences,
        IDocumentVersionRepository versions,
        IFileReferenceRepository fileRefs,
        IFileStorageProvider storage,
        ICurrentUserService currentUser,
        ILogger<IngestExternalDocumentCommandHandler> log,
        IUnitOfWork uow)
    {
        _documents   = documents;
        _categories  = categories;
        _departments = departments;
        _sequences   = sequences;
        _versions    = versions;
        _fileRefs    = fileRefs;
        _storage     = storage;
        _currentUser = currentUser;
        _log         = log;
        _uow         = uow;
    }

    public async Task<DocumentDto> Handle(IngestExternalDocumentCommand request, CancellationToken ct)
    {
        _log.LogInformation("Ingesting external document: {Title}", request.Title);
        
        var userId = _currentUser.UserId;
        if (userId == Guid.Empty)
            throw new UnauthorizedAccessException("External ingestion requires an authenticated administrative context.");

        var finalCode = request.DocumentCode;
        if (string.IsNullOrWhiteSpace(finalCode))
        {
            if (!request.DepartmentId.HasValue)
                throw new AppValidationException("Department is required for automatic code generation.");

            var category = await _categories.GetByIdAsync(request.CategoryId, ct)
                ?? throw new NotFoundException("Category", request.CategoryId);

            var department = await _departments.GetByIdAsync(request.DepartmentId.Value, ct)
                ?? throw new NotFoundException("Department", request.DepartmentId.Value);

            var nextNumber = await _sequences.GetNextNumberAsync(request.CategoryId, request.DepartmentId.Value, ct);
            finalCode = $"{category.Code}-{department.Code}-{nextNumber:D3}-EXT";
        }

        // 1. Create Document first to get the Id for the storage prefix
        var document = Document.Create(
            finalCode,
            request.Title,
            request.CategoryId,
            request.DepartmentId,
            userId,
            request.ConfidentialityLevel?.ToLowerInvariant() ?? "internal",
            request.Tags,
            null, // No effective date needed for archived records unless specified
            null,
            request.RetentionMonths,
            userId);

        document.SetMetadata(request.Metadata);
        document.SetState(DocumentState.Archived);

        // 2. Upload to storage (using DocumentCode as prefix)
        var uploadResult = await _storage.UploadAsync(request.FileContent, request.FileName, request.ContentType, document.DocumentCode, ct);

        await _documents.AddAsync(document, ct);
        await _uow.SaveChangesAsync(ct);

        // 3. Create Version
        var version = DocumentVersion.Create(document.Id, 1, 0, "Ingested from external system", userId);
        version.SetState(DocumentState.Archived);
        await _versions.AddAsync(version, ct);
        await _uow.SaveChangesAsync(ct);

        // 4. Create File Reference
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
        
        // 5. Finalize Link
        document.SetActiveVersion(version.Id);
        await _uow.SaveChangesAsync(ct);

        var saved = await _documents.GetByIdAsync(document.Id, ct)
                    ?? throw new InvalidOperationException("Failed to finalize ingested document.");

        _log.LogInformation("External document '{Code}' ingested successfully.", finalCode);
        return DocumentMapper.ToDto(saved);
    }
}
