using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Documents.EventHandlers;
using DCS.Application.Interfaces;
using DCS.Domain;
using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Exceptions;
using DCS.Domain.Interfaces.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DCS.Application.Documents.Commands.SubmitForReview;

public class SubmitForReviewCommandHandler : IRequestHandler<SubmitForReviewCommand, WorkflowSubmitResultDto>
{
    private readonly IDocumentRepository        _documents;
    private readonly IDocumentVersionRepository _versions;
    private readonly IFileReferenceRepository   _fileRefs;
    private readonly IWorkflowRepository        _workflow;
    private readonly ICurrentUserService        _currentUser;
    private readonly INotificationService       _notifications;
    private readonly IPublisher                 _publisher;
    private readonly IUnitOfWork                _uow;
    private readonly IFileStorageProvider       _storage;
    private readonly IDocumentConversionService _conversion;
    private readonly ILogger<SubmitForReviewCommandHandler> _logger;

    public SubmitForReviewCommandHandler(
        IDocumentRepository documents,
        IDocumentVersionRepository versions,
        IFileReferenceRepository fileRefs,
        IWorkflowRepository workflow,
        ICurrentUserService currentUser,
        INotificationService notifications,
        IPublisher publisher,
        IUnitOfWork uow,
        IFileStorageProvider storage,
        IDocumentConversionService conversion,
        ILogger<SubmitForReviewCommandHandler> logger)
    {
        _documents   = documents;
        _versions    = versions;
        _fileRefs    = fileRefs;
        _workflow    = workflow;
        _currentUser = currentUser;
        _notifications = notifications;
        _publisher   = publisher;
        _uow         = uow;
        _storage     = storage;
        _conversion  = conversion;
        _logger      = logger;
    }

    public async Task<WorkflowSubmitResultDto> Handle(SubmitForReviewCommand request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct)
                       ?? throw new NotFoundException("Document", request.DocumentId);

        var version = await _versions.GetByIdAsync(request.VersionId, ct)
                      ?? throw new NotFoundException("DocumentVersion", request.VersionId);

        if (version.DocumentId != request.DocumentId)
            throw new NotFoundException("DocumentVersion", request.VersionId);

        if (version.State != DocumentState.Draft)
            throw new DomainException($"Only Draft versions can be submitted for review. Current state: {version.State}.");

        // FR-009a: concurrent in-review guard
        if (await _documents.HasVersionInReviewAsync(request.DocumentId, ct))
            throw new VersionInReviewException(request.DocumentId);

        // Resolve workflow template: category template or system default
        var template = document.Category?.WorkflowTemplateId is not null
            ? await _workflow.GetTemplateWithStepsAsync(document.Category.WorkflowTemplateId.Value, ct)
            : null;

        if (template is null || !template.Steps.Any())
            throw new InvalidOperationException("No workflow template is configured for this document's category.");

        var firstStep = template.Steps.OrderBy(s => s.StepOrder).First();

        // Transition version → InReview
        DocumentStateMachine.Transition(version.State, WorkflowAction.SubmitForReview);
        version.SetState(DocumentState.InReview);
        document.SetState(DocumentState.InReview);

        // Create WorkflowInstance + first WorkflowStepInstance
        var instance = WorkflowInstance.Create(version.Id, template.Id, firstStep.StepOrder);
        await _workflow.AddInstanceAsync(instance, ct);
        await _uow.SaveChangesAsync(ct);

        version.SetWorkflowInstance(instance.Id);

        var stepInstance = WorkflowStepInstance.Create(instance.Id, firstStep.Id, firstStep.StepOrder, isActive: true);
        await _workflow.AddStepInstanceAsync(stepInstance, ct);

        // Create pending step instances for remaining steps
        foreach (var step in template.Steps.OrderBy(s => s.StepOrder).Skip(1))
        {
            var pending = WorkflowStepInstance.Create(instance.Id, step.Id, step.StepOrder, isActive: false);
            await _workflow.AddStepInstanceAsync(pending, ct);
        }

        // ── PDF review copy ────────────────────────────────────────────────────
        // Fetch the source file, convert to PDF, and store as ReviewCopy so
        // approvers always see an immutable rendition of what was submitted.
        // IF a review copy already exists (uploaded manually), skip conversion.
        var existingPdf = await _fileRefs.GetByRoleForVersionAsync(version.Id, FileRole.ReviewCopy, ct);
        if (existingPdf is null)
        {
            var sourceRef = await _fileRefs.GetByRoleForVersionAsync(version.Id, FileRole.Source, ct);
            if (sourceRef is not null)
            {
                _logger.LogInformation("No manual PDF provided. Attempting automatic conversion via Gotenberg for version {VersionId}", version.Id);
                
                try 
                {
                    await using var sourceStream = await _storage.DownloadAsync(sourceRef.ObjectKey, ct);
                    await using var pdfStream    = await _conversion.ConvertToPdfAsync(sourceStream, sourceRef.FileName, ct);

                    var pdfFileName = Path.ChangeExtension(sourceRef.FileName, ".pdf");
                    var pdfResult   = await _storage.UploadAsync(pdfStream, pdfFileName, "application/pdf", document.DocumentCode, ct);

                    var pdfRef = FileReference.Create(
                        version.Id,
                        pdfResult.StorageProvider,
                        pdfResult.ObjectKey,
                        pdfResult.FileName,
                        pdfResult.FileSizeBytes,
                        "application/pdf",
                        pdfResult.ChecksumSha256,
                        _currentUser.UserId,
                        FileRole.ReviewCopy);

                    await _fileRefs.AddAsync(pdfRef, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Gotenberg conversion failed for version {VersionId}. Document will proceed but approvers may see source file directly.", version.Id);
                    // We don't throw here to allow submission to proceed if the user is okay with source-only
                    // But usually, the UI should ensure a PDF is uploaded if Gotenberg is unreliable.
                }
            }
        }
        else 
        {
            _logger.LogInformation("Using manually uploaded PDF review copy for version {VersionId}", version.Id);
        }

        await _versions.UpdateAsync(version, ct);
        await _documents.UpdateAsync(document, ct);
        await _uow.SaveChangesAsync(ct);

        // Notify users holding the first step's required role
        await _publisher.Publish(new DocumentSubmittedNotification(
            document.Id,
            document.DocumentCode,
            document.Title,
            version.Id,
            version.VersionLabel,
            firstStep.RequiredRoleId), ct);

        return new WorkflowSubmitResultDto(
            document.Id,
            version.Id,
            version.VersionLabel,
            "in_review",
            instance.Id,
            new WorkflowCurrentStepDto(
                firstStep.StepOrder,
                firstStep.Name,
                firstStep.RequiredRole?.Name ?? string.Empty,
                firstStep.QuorumType.ToString().ToLowerInvariant()));
    }
}
