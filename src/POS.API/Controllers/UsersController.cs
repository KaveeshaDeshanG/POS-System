using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.DTOs;
using POS.Application.Interfaces;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public class UsersController(IUserService userService) : ControllerBase
{
    // ── GET /api/users ───────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await userService.GetAllAsync());

    // ── GET /api/users/{id} ──────────────────────────────────────────────
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var user = await userService.GetByIdAsync(id);
        return user is null ? NotFound() : Ok(user);
    }

    // ── POST /api/users ──────────────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
    {
        var (success, errors) = await userService.CreateAsync(dto);
        if (!success)
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["user"] = errors }));
        return Ok(new { message = "User created successfully." });
    }

    // ── PUT /api/users/{id} ──────────────────────────────────────────────
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateUserDto dto)
    {
        var success = await userService.UpdateAsync(id, dto);
        return success ? Ok(new { message = "User updated." }) : NotFound();
    }

    // ── PUT /api/users/{id}/role ─────────────────────────────────────────
    [HttpPut("{id}/role")]
    public async Task<IActionResult> ChangeRole(string id, [FromBody] ChangeUserRoleDto dto)
    {
        var success = await userService.ChangeRoleAsync(id, dto);
        if (!success)
            return BadRequest(new ProblemDetails { Title = "Invalid role", Detail = "Role must be 'Admin' or 'Cashier'." });
        return Ok(new { message = "Role updated." });
    }

    // ── POST /api/users/{id}/reset-password ──────────────────────────────
    [HttpPost("{id}/reset-password")]
    public async Task<IActionResult> ResetPassword(string id, [FromBody] AdminResetPasswordDto dto)
    {
        var (success, errors) = await userService.ResetPasswordAsync(id, dto);
        if (!success)
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["password"] = errors }));
        return Ok(new { message = "Password reset. All user sessions have been terminated." });
    }

    // ── POST /api/users/{id}/toggle-active ───────────────────────────────
    [HttpPost("{id}/toggle-active")]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var success = await userService.ToggleActiveAsync(id);
        return success ? Ok(new { message = "User status updated." }) : NotFound();
    }
}
