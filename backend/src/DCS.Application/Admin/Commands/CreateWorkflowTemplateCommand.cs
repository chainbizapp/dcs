using DCS.Application.Common;
using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Commands;

public record WorkflowStepInput(int StepOrder, string Name, Guid RequiredRoleId, QuorumType QuorumType);

public record CreateWorkflowTemplateCommand(
    string  Name,
    string? Description,
    List<WorkflowStepInput> Steps
) : IRequest<WorkflowTemplateAdminDto>, IRequiresPermission
{
    public IReadOnlyList<string> RequiredPermissions => ["admin:all"];
}

public record WorkflowTemplateAdminDto(
    Guid   Id,
    string Name,
    string? Description,
    List<WorkflowStepAdminDto> Steps
);

public record WorkflowStepAdminDto(
    Guid       Id,
    int        StepOrder,
    string     Name,
    Guid       RequiredRoleId,
    string     RequiredRoleName,
    QuorumType QuorumType
);

public class CreateWorkflowTemplateCommandHandler
    : IRequestHandler<CreateWorkflowTemplateCommand, WorkflowTemplateAdminDto>
{
    private readonly IWorkflowRepository _workflow;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork        _uow;

    public CreateWorkflowTemplateCommandHandler(
        IWorkflowRepository workflow,
        ICurrentUserService currentUser,
        IUnitOfWork        uow)
    {
        _workflow    = workflow;
        _currentUser = currentUser;
        _uow         = uow;
    }

    public async Task<WorkflowTemplateAdminDto> Handle(CreateWorkflowTemplateCommand request, CancellationToken ct)
    {
        var template = WorkflowTemplate.Create(request.Name, request.Description, _currentUser.UserId);
        await _workflow.AddTemplateAsync(template, ct);
        await _uow.SaveChangesAsync(ct);

        var stepDtos = new List<WorkflowStepAdminDto>();
        foreach (var s in request.Steps.OrderBy(s => s.StepOrder))
        {
            var step = WorkflowStep.Create(template.Id, s.StepOrder, s.Name, s.RequiredRoleId, s.QuorumType);
            await _workflow.AddWorkflowStepAsync(step, ct);
            stepDtos.Add(new WorkflowStepAdminDto(step.Id, step.StepOrder, step.Name,
                step.RequiredRoleId, string.Empty, step.QuorumType));
        }

        await _uow.SaveChangesAsync(ct);

        return new WorkflowTemplateAdminDto(template.Id, template.Name, template.Description, stepDtos);
    }
}
