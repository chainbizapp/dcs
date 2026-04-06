using DCS.Domain.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCS.Api.Controllers;

[ApiController]
[Route("api/v1/departments")]
[Authorize]
public class DepartmentsController : ControllerBase
{
    private readonly IDepartmentRepository _departments;

    public DepartmentsController(IDepartmentRepository departments)
        => _departments = departments;

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DepartmentDto>>> Get(CancellationToken ct)
    {
        var items = await _departments.ListAllAsync(ct);
        return Ok(items.Select(d => new DepartmentDto(d.Id, d.Name, d.Code, d.Description)));
    }
}

public record DepartmentDto(Guid Id, string Name, string Code, string? Description);
