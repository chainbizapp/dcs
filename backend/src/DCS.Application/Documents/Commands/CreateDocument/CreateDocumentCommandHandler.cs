using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DCS.Application.Documents.Commands.CreateDocument;

public class CreateDocumentCommandHandler : IRequestHandler<CreateDocumentCommand, DocumentDto>
{
    private readonly IDocumentRepository _documents;
    private readonly IDocumentCategoryRepository _categories;
    private readonly IDepartmentRepository _departments;
    private readonly IDocumentSequenceRepository _sequences;
    private readonly IDocumentVersionRepository _versions;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<CreateDocumentCommandHandler> _log;
    private readonly IUnitOfWork        _uow;
 
    public CreateDocumentCommandHandler(
        IDocumentRepository documents,
        IDocumentCategoryRepository categories,
        IDepartmentRepository departments,
        IDocumentSequenceRepository sequences,
        IDocumentVersionRepository versions,
        ICurrentUserService currentUser,
        ILogger<CreateDocumentCommandHandler> log,
        IUnitOfWork uow)
    {
        _documents    = documents;
        _categories   = categories;
        _departments  = departments;
        _sequences    = sequences;
        _versions     = versions;
        _currentUser  = currentUser;
        _log          = log;
        _uow          = uow;
    }
 
    public async Task<DocumentDto> Handle(CreateDocumentCommand request, CancellationToken ct)
    {
        _log.LogInformation("Creating new document: {Title}", request.Title);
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
        if (userId == Guid.Empty)
        {
            _log.LogWarning("User identity could not be resolved from ICurrentUserService.");
            throw new UnauthorizedAccessException("Your user identity could not be resolved. Please ensure you are logged in correctly.");
        }
 
        var document = Document.Create(
            finalCode,
            request.Title,
            request.CategoryId,
            request.DepartmentId,
            userId,
            request.ConfidentialityLevel?.ToLowerInvariant() ?? "internal",
            request.Tags,
            request.EffectiveDate,
            request.ReviewDueDate,
            request.RetentionMonths,
            userId);
 
        // Stage 1: Insert Document alone (ActiveVersionId is null).
        // This avoids circular dependency with DocumentVersion.
        _log.LogInformation("Stage 1: Saving Document entity...");
        await _documents.AddAsync(document, ct);
        await _uow.SaveChangesAsync(ct);
 
        // Stage 2: Insert Version linking to the saved Document.
        _log.LogInformation("Stage 2: Creating and saving initial DocumentVersion...");
        var version = DocumentVersion.Create(document.Id, 1, 0, "Initial version", userId);
        await _versions.AddAsync(version, ct);
        await _uow.SaveChangesAsync(ct);
 
        // Stage 3: Link active version back to Document.
        _log.LogInformation("Stage 3: Linking ActiveVersion and final save.");
        document.SetActiveVersion(version.Id);
        await _uow.SaveChangesAsync(ct);
 
        // Reload with navigation properties
        var saved = await _documents.GetByIdAsync(document.Id, ct)
                    ?? throw new InvalidOperationException("Document not found after creation.");
 
        _log.LogInformation("Document '{Code}' created successfully.", finalCode);
        return DocumentMapper.ToDto(saved);
    }
}
