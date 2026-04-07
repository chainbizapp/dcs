using DCS.Application.Common;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Commands;

public record DeleteWorkflowTemplateCommand(Guid Id) : IRequest, IRequiresPermission
{
    public IReadOnlyList<string> RequiredPermissions => ["admin:all"];
}

public class DeleteWorkflowTemplateCommandHandler : IRequestHandler<DeleteWorkflowTemplateCommand>
{
    private readonly IWorkflowRepository _workflow;
    private readonly IUnitOfWork         _uow;

    public DeleteWorkflowTemplateCommandHandler(IWorkflowRepository workflow, IUnitOfWork uow)
    {
        _workflow = workflow;
        _uow      = uow;
    }

    public async Task Handle(DeleteWorkflowTemplateCommand request, CancellationToken ct)
    {
        if (await _workflow.HasActiveUsageAsync(request.Id, ct))
            throw new InvalidOperationException(
                "Cannot delete a workflow template that is assigned to one or more document categories.");

        var template = await _workflow.GetTemplateByIdAsync(request.Id, ct)
            ?? throw new KeyNotFoundException($"Workflow template {request.Id} not found.");

        await _workflow.RemoveAllStepsAsync(request.Id, ct);
        template.Delete();
        await _workflow.UpdateTemplateAsync(template, ct);
        await _uow.SaveChangesAsync(ct);
    }
}
