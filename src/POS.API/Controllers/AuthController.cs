using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using POS.Application.DTOs;
using POS.Application.Interfaces;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController(IAuthService authService) : ControllerBase
{
    private string IpAddress =>
        HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "unknown";

    // ── POST /api/auth/login ─────────────────────────────────────────────
    /// <summary>Authenticate and receive access + refresh tokens.</summary>
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var (response, error) = await authService.LoginAsync(dto, IpAddress);
        if (response is null)
            return Unauthorized(new ProblemDetails
            {
                Title = "Authentication Failed",
                Detail = error,
                Status = StatusCodes.Status401Unauthorized
            });
        return Ok(response);
    }

    // ── POST /api/auth/register ──────────────────────────────────────────
    /// <summary>Register a new user (Admin only).</summary>
    [HttpPost("register")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var (success, errors) = await authService.RegisterAsync(dto);
        if (!success)
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["registration"] = errors }));
        return Ok(new { message = "User registered successfully." });
    }

    // ── POST /api/auth/refresh ───────────────────────────────────────────
    /// <summary>Exchange a valid refresh token for a new token pair.</summary>
    [HttpPost("refresh")]
    [EnableRateLimiting("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto dto)
    {
        var (response, error) = await authService.RefreshTokenAsync(dto, IpAddress);
        if (response is null)
            return Unauthorized(new ProblemDetails
            {
                Title = "Token Refresh Failed",
                Detail = error,
                Status = StatusCodes.Status401Unauthorized
            });
        return Ok(response);
    }

    // ── POST /api/auth/revoke ────────────────────────────────────────────
    /// <summary>Revoke a specific refresh token (logout single device).</summary>
    [HttpPost("revoke")]
    [Authorize]
    public async Task<IActionResult> Revoke([FromBody] RevokeTokenDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var success = await authService.RevokeTokenAsync(dto.RefreshToken, userId, IpAddress);
        if (!success)
            return BadRequest(new ProblemDetails { Title = "Revoke Failed", Detail = "Token not found or already revoked." });
        return Ok(new { message = "Token revoked successfully." });
    }

    // ── POST /api/auth/logout ────────────────────────────────────────────
    /// <summary>Logout from all devices by revoking all refresh tokens.</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await authService.RevokeAllUserTokensAsync(userId, IpAddress);
        return Ok(new { message = "Logged out from all devices." });
    }

    // ── GET /api/auth/me ─────────────────────────────────────────────────
    /// <summary>Get the current authenticated user's profile.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var profile = await authService.GetProfileAsync(userId);
        return profile is null ? NotFound() : Ok(profile);
    }

    // ── PUT /api/auth/profile ────────────────────────────────────────────
    /// <summary>Update the current user's display name.</summary>
    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var success = await authService.UpdateProfileAsync(userId, dto);
        return success ? Ok(new { message = "Profile updated." }) : BadRequest();
    }

    // ── POST /api/auth/change-password ───────────────────────────────────
    /// <summary>Change the current user's password (revokes all sessions).</summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var success = await authService.ChangePasswordAsync(userId, dto);
        if (!success)
            return BadRequest(new ProblemDetails
            {
                Title = "Password Change Failed",
                Detail = "Current password is incorrect or the new password does not meet requirements."
            });
        return Ok(new { message = "Password changed. All active sessions have been terminated." });
    }
}
