using DCS.Api.Authorization;
using DCS.Application.Admin.Commands;
using DCS.Application.Admin.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCS.Api.Controllers;

/// <summary>Administration endpoints. All require SystemAdministrator role (admin:all permission).</summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Policy = Policies.CanManageAdmin)]
public class AdminController : ControllerBase
{
    private readonly IMediator _mediator;

    public AdminController(IMediator mediator) => _mediator = mediator;

    // ─── Categories ──────────────────────────────────────────────────────────

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken ct)
        => Ok(await _mediator.Send(new GetAdminCategoriesQuery(), ct));

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(
        [FromBody] CreateCategoryRequest body, CancellationToken ct)
    {
        var result = await _mediator.Send(new CreateCategoryCommand(
            body.Name, body.Code, body.Description, body.WorkflowTemplateId, body.RetentionMonths), ct);
        return CreatedAtAction(nameof(GetCategories), new { id = result.Id }, result);
    }

    [HttpPatch("categories/{id:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid id,
        [FromBody] UpdateCategoryRequest body, CancellationToken ct)
    {
        await _mediator.Send(new UpdateCategoryCommand(
            id, body.Name, body.Code, body.Description, body.WorkflowTemplateId, body.RetentionMonths), ct);
        return NoContent();
    }

    [HttpDelete("categories/{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteCategoryCommand(id), ct);
        return NoContent();
    }

    // ─── Departments ─────────────────────────────────────────────────────────

    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartments(CancellationToken ct)
        => Ok(await _mediator.Send(new GetAdminDepartmentsQuery(), ct));

    [HttpPost("departments")]
    public async Task<IActionResult> CreateDepartment(
        [FromBody] CreateDepartmentRequest body, CancellationToken ct)
    {
        var result = await _mediator.Send(new CreateDepartmentCommand(
            body.Name, body.Code, body.Description), ct);
        return CreatedAtAction(nameof(GetDepartments), new { id = result.Id }, result);
    }

    // ─── Roles ───────────────────────────────────────────────────────────────

    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles(CancellationToken ct)
        => Ok(await _mediator.Send(new GetRolesQuery(), ct));

    // ─── Workflow Templates ───────────────────────────────────────────────────

    [HttpGet("workflow-templates")]
    public async Task<IActionResult> GetWorkflowTemplates(CancellationToken ct)
        => Ok(await _mediator.Send(new GetWorkflowTemplatesQuery(), ct));

    [HttpPost("workflow-templates")]
    public async Task<IActionResult> CreateWorkflowTemplate(
        [FromBody] CreateWorkflowTemplateRequest body, CancellationToken ct)
    {
        var steps = body.Steps.Select(s =>
            new WorkflowStepInput(s.StepOrder, s.Name, s.RequiredRoleId, s.QuorumType)).ToList();
        var result = await _mediator.Send(
            new CreateWorkflowTemplateCommand(body.Name, body.Description, steps), ct);
        return CreatedAtAction(nameof(GetWorkflowTemplates), new { id = result.Id }, result);
    }

    [HttpPatch("workflow-templates/{id:guid}")]
    public async Task<IActionResult> UpdateWorkflowTemplate(Guid id,
        [FromBody] UpdateWorkflowTemplateRequest body, CancellationToken ct)
    {
        var steps = body.Steps.Select(s =>
            new WorkflowStepInput(s.StepOrder, s.Name, s.RequiredRoleId, s.QuorumType)).ToList();
        await _mediator.Send(new UpdateWorkflowTemplateCommand(id, body.Name, body.Description, steps), ct);
        return NoContent();
    }

    [HttpDelete("workflow-templates/{id:guid}")]
    public async Task<IActionResult> DeleteWorkflowTemplate(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteWorkflowTemplateCommand(id), ct);
        return NoContent();
    }

    // ─── Users ───────────────────────────────────────────────────────────────

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? q,
        [FromQuery] Guid?   roleId,
        [FromQuery] Guid?   departmentId,
        [FromQuery] int     page     = 1,
        [FromQuery] int     pageSize = 25,
        CancellationToken ct = default)
        => Ok(await _mediator.Send(new GetUsersQuery(q, roleId, departmentId, page, pageSize), ct));

    [HttpPost("users/{userId:guid}/roles")]
    public async Task<IActionResult> AssignRole(Guid userId,
        [FromBody] AssignRoleRequest body, CancellationToken ct)
    {
        await _mediator.Send(new AssignUserRoleCommand(userId, body.RoleId), ct);
        return NoContent();
    }

    [HttpDelete("users/{userId:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> RemoveRole(Guid userId, Guid roleId, CancellationToken ct)
    {
        await _mediator.Send(new RemoveUserRoleCommand(userId, roleId), ct);
        return NoContent();
    }

    [HttpPatch("users/{userId:guid}")]
    public async Task<IActionResult> UpdateUser(Guid userId,
        [FromBody] UpdateUserRequest body, CancellationToken ct)
    {
        await _mediator.Send(new UpdateUserCommand(
            userId,
            body.Position,
            body.PhoneNumber,
            body.NotificationEmail,
            body.DepartmentId,
            body.Alias), ct);
        return NoContent();
    }

    // ─── System Settings ─────────────────────────────────────────────────────

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings(CancellationToken ct)
        => Ok(await _mediator.Send(new GetSystemSettingsQuery(), ct));

    [HttpPut("settings/{key}")]
    public async Task<IActionResult> UpdateSetting(string key,
        [FromBody] UpdateSettingRequest body, CancellationToken ct)
    {
        await _mediator.Send(new UpdateSystemSettingCommand(key, body.Value), ct);
        return NoContent();
    }

    // ─── Request bodies ───────────────────────────────────────────────────────

    public record CreateCategoryRequest(
        string  Name,
        string  Code,
        string? Description,
        Guid?   WorkflowTemplateId,
        int?    RetentionMonths);

    public record UpdateCategoryRequest(
        string  Name,
        string  Code,
        string? Description,
        Guid?   WorkflowTemplateId,
        int?    RetentionMonths);

    public record CreateDepartmentRequest(string Name, string Code, string? Description);

    public record CreateWorkflowTemplateRequest(
        string  Name,
        string? Description,
        List<WorkflowStepRequest> Steps);

    public record UpdateWorkflowTemplateRequest(
        string  Name,
        string? Description,
        List<WorkflowStepRequest> Steps);

    public record WorkflowStepRequest(
        int    StepOrder,
        string Name,
        Guid   RequiredRoleId,
        DCS.Domain.Enums.QuorumType QuorumType);

    public record AssignRoleRequest(Guid RoleId);

    public record UpdateUserRequest(
        string  Position,
        string? PhoneNumber,
        string? NotificationEmail,
        Guid?   DepartmentId,
        string? Alias);

    public record UpdateSettingRequest(string Value);
}
