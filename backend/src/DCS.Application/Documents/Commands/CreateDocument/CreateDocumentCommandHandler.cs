using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Commands.CreateDocument;

public class CreateDocumentCommandHandler : IRequestHandler<CreateDocumentCommand, DocumentDto>
{
    private readonly IDocumentRepository _documents;
    private readonly IDocumentCategoryRepository _categories;
    private readonly IDepartmentRepository _departments;
    private readonly IDocumentSequenceRepository _sequences;
    private readonly IDocumentVersionRepository _versions;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork        _uow;

    public CreateDocumentCommandHandler(
        IDocumentRepository documents,
        IDocumentCategoryRepository categories,
        IDepartmentRepository departments,
        IDocumentSequenceRepository sequences,
        IDocumentVersionRepository versions,
        ICurrentUserService currentUser,
        IUnitOfWork uow)
    {
        _documents    = documents;
        _categories   = categories;
        _departments  = departments;
        _sequences    = sequences;
        _versions     = versions;
        _currentUser  = currentUser;
        _uow          = uow;
    }

    public async Task<DocumentDto> Handle(CreateDocumentCommand request, CancellationToken ct)
    {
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
            finalCode = $"{category.Code}-{department.Code}-{nextNumber:D3}";
        }

        if (await _documents.CodeExistsAsync(finalCode, ct))
            throw new ConflictException($"Document code '{finalCode}' already exists.");

        var userId = _currentUser.UserId;

        var document = Document.Create(
            finalCode,
            request.Title,
            request.CategoryId,
            request.DepartmentId,
            userId,
            request.ConfidentialityLevel.ToLowerInvariant(),
            request.Tags,
            request.EffectiveDate,
            request.ReviewDueDate,
            request.RetentionMonths,
            userId);

        await _documents.AddAsync(document, ct);

        // Create initial version v1.0
        var version = DocumentVersion.Create(document.Id, 1, 0, "Initial version", userId);
        await _versions.AddAsync(version, ct);
        
        document.SetActiveVersion(version.Id);
        await _uow.SaveChangesAsync(ct);

        // Reload with navigation properties
        var saved = await _documents.GetByIdAsync(document.Id, ct)
                    ?? throw new InvalidOperationException("Document not found after creation.");

        return DocumentMapper.ToDto(saved);
    }
}
