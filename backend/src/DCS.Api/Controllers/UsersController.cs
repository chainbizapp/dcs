using DCS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DCS.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly ICurrentUserService _currentUserService;

    public UsersController(ICurrentUserService currentUserService)
    {
        _currentUserService = currentUserService;
    }

    [HttpGet("me")]
    public IActionResult GetMe()
    {
        return Ok(new
        {
            id = _currentUserService.UserId,
            displayName = _currentUserService.DisplayName,
            alias = _currentUserService.Alias,
            permissions = _currentUserService.Permissions
        });
    }
}
