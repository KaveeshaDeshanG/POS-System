using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Domain.Entities;
using POS.Infrastructure.Data;
using POS.Infrastructure.Identity;

namespace POS.Infrastructure.Services;

public class AuthService(
    UserManager<AppUser> userManager,
    IConfiguration config,
    AppDbContext db) : IAuthService
{
    // ── Login ────────────────────────────────────────────────────────────────
    public async Task<(AuthResponseDto? Response, string? Error)> LoginAsync(LoginDto dto, string ipAddress)
    {
        var user = await userManager.FindByEmailAsync(dto.Email);

        if (user is null)
        {
            await WriteAuditAsync(null, dto.Email, "LOGIN_FAILED", ipAddress, false, "User not found");
            return (null, "Invalid email or password.");
        }

        if (!user.IsActive)
        {
            await WriteAuditAsync(user.Id, dto.Email, "LOGIN_FAILED", ipAddress, false, "Account deactivated");
            return (null, "Your account has been deactivated. Contact an administrator.");
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            var lockoutEnd = await userManager.GetLockoutEndDateAsync(user);
            var remaining = lockoutEnd.HasValue ? (int)(lockoutEnd.Value - DateTimeOffset.UtcNow).TotalMinutes + 1 : 15;
            await WriteAuditAsync(user.Id, dto.Email, "LOGIN_LOCKED", ipAddress, false, "Account locked out");
            return (null, $"Account is temporarily locked due to multiple failed attempts. Try again in {remaining} minute(s).");
        }

        if (!await userManager.CheckPasswordAsync(user, dto.Password))
        {
            await userManager.AccessFailedAsync(user);
            var failCount = await userManager.GetAccessFailedCountAsync(user);
            var maxAttempts = userManager.Options.Lockout.MaxFailedAccessAttempts;
            var remaining = maxAttempts - failCount;
            await WriteAuditAsync(user.Id, dto.Email, "LOGIN_FAILED", ipAddress, false, $"Invalid password (attempt {failCount}/{maxAttempts})");

            var message = remaining > 0
                ? $"Invalid email or password. {remaining} attempt(s) remaining before lockout."
                : "Account locked due to too many failed attempts.";
            return (null, message);
        }

        // Success — reset lockout counter
        await userManager.ResetAccessFailedCountAsync(user);
        user.LastLoginAt = DateTime.UtcNow;
        user.LastLoginIp = ipAddress;
        await userManager.UpdateAsync(user);

        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, accessExpires) = GenerateAccessToken(user, roles);
        var refreshToken = await CreateRefreshTokenAsync(user.Id, ipAddress, dto.DeviceInfo);

        await WriteAuditAsync(user.Id, dto.Email, "LOGIN_SUCCESS", ipAddress, true);
        await db.SaveChangesAsync();

        return (new AuthResponseDto(
            accessToken, refreshToken.Token,
            user.Id, user.Email!, user.FullName, roles.ToList(),
            accessExpires, refreshToken.ExpiresAt), null);
    }

    // ── Register ─────────────────────────────────────────────────────────────
    public async Task<(bool Success, string[] Errors)> RegisterAsync(RegisterDto dto)
    {
        if (await userManager.FindByEmailAsync(dto.Email) is not null)
            return (false, ["A user with this email already exists."]);

        var user = new AppUser
        {
            FullName = dto.FullName,
            Email = dto.Email,
            UserName = dto.Email,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return (false, result.Errors.Select(e => e.Description).ToArray());

        var role = dto.Role is "Admin" or "Cashier" ? dto.Role : "Cashier";
        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return (false, roleResult.Errors.Select(e => e.Description).ToArray());
        }

        await WriteAuditAsync(user.Id, dto.Email, "USER_REGISTERED", null, true, $"Role: {role}");
        await db.SaveChangesAsync();
        return (true, []);
    }

    // ── Refresh Token ─────────────────────────────────────────────────────────
    public async Task<(TokenResponseDto? Response, string? Error)> RefreshTokenAsync(
        RefreshTokenRequestDto dto, string ipAddress)
    {
        var principal = GetPrincipalFromExpiredToken(dto.AccessToken);
        if (principal is null)
            return (null, "Invalid access token.");

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return (null, "Invalid access token.");

        var storedToken = await db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == dto.RefreshToken && t.UserId == userId);

        if (storedToken is null)
            return (null, "Invalid refresh token.");

        if (storedToken.IsRevoked)
        {
            // Token was already used — possible theft. Revoke the entire family.
            await RevokeFamilyAsync(storedToken.FamilyId, ipAddress, "Reuse detected — possible theft");
            await db.SaveChangesAsync();
            await WriteAuditAsync(userId, null, "TOKEN_REUSE_DETECTED", ipAddress, false, $"Family: {storedToken.FamilyId}");
            return (null, "Refresh token has already been used. All sessions revoked for security.");
        }

        if (storedToken.IsExpired)
            return (null, "Refresh token has expired. Please log in again.");

        var user = await userManager.FindByIdAsync(userId);
        if (user is null || !user.IsActive)
            return (null, "User not found or deactivated.");

        // Rotate: revoke old, issue new in same family
        storedToken.RevokedAt = DateTime.UtcNow;
        storedToken.RevokedByIp = ipAddress;
        storedToken.RevokeReason = "Replaced by refresh";

        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, accessExpires) = GenerateAccessToken(user, roles);
        var newRefreshToken = await CreateRefreshTokenAsync(user.Id, ipAddress, storedToken.DeviceInfo, storedToken.FamilyId);
        storedToken.ReplacedByToken = newRefreshToken.Token;

        await WriteAuditAsync(userId, user.Email, "TOKEN_REFRESHED", ipAddress, true);
        await db.SaveChangesAsync();

        return (new TokenResponseDto(accessToken, newRefreshToken.Token, accessExpires, newRefreshToken.ExpiresAt), null);
    }

    // ── Revoke Token ─────────────────────────────────────────────────────────
    public async Task<bool> RevokeTokenAsync(string refreshToken, string userId, string ipAddress)
    {
        var token = await db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == refreshToken && t.UserId == userId);

        if (token is null || !token.IsActive) return false;

        token.RevokedAt = DateTime.UtcNow;
        token.RevokedByIp = ipAddress;
        token.RevokeReason = "Revoked by user";

        await WriteAuditAsync(userId, null, "TOKEN_REVOKED", ipAddress, true);
        await db.SaveChangesAsync();
        return true;
    }

    // ── Revoke All User Tokens ────────────────────────────────────────────────
    public async Task<bool> RevokeAllUserTokensAsync(string userId, string ipAddress)
    {
        var tokens = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > DateTime.UtcNow)
            .ToListAsync();

        foreach (var t in tokens)
        {
            t.RevokedAt = DateTime.UtcNow;
            t.RevokedByIp = ipAddress;
            t.RevokeReason = "Logout all sessions";
        }

        await WriteAuditAsync(userId, null, "LOGOUT_ALL", ipAddress, true, $"Revoked {tokens.Count} token(s)");
        await db.SaveChangesAsync();
        return true;
    }

    // ── Change Password ───────────────────────────────────────────────────────
    public async Task<bool> ChangePasswordAsync(string userId, ChangePasswordDto dto)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return false;

        var result = await userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
        if (!result.Succeeded) return false;

        // Revoke all refresh tokens on password change (security best practice)
        await RevokeAllUserTokensAsync(userId, "server");
        await WriteAuditAsync(userId, user.Email, "PASSWORD_CHANGED", null, true);
        return true;
    }

    // ── Update Profile ────────────────────────────────────────────────────────
    public async Task<bool> UpdateProfileAsync(string userId, UpdateProfileDto dto)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return false;
        user.FullName = dto.FullName;
        var result = await userManager.UpdateAsync(user);
        return result.Succeeded;
    }

    // ── Get Profile ───────────────────────────────────────────────────────────
    public async Task<ProfileDto?> GetProfileAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return null;
        var roles = await userManager.GetRolesAsync(user);
        return new ProfileDto(user.Id, user.FullName, user.Email!, roles.ToList(),
            user.IsActive, user.CreatedAt, user.LastLoginAt, user.LastLoginIp);
    }

    // ── Private Helpers ───────────────────────────────────────────────────────
    private (string Token, DateTime Expires) GenerateAccessToken(AppUser user, IList<string> roles)
    {
        var jwtKey = config["Jwt:Key"] ?? throw new InvalidOperationException("JWT key not configured.");
        var expiryMinutes = int.TryParse(config["Jwt:AccessTokenExpiryMinutes"], out var m) ? m : 15;
        var expires = DateTime.UtcNow.AddMinutes(expiryMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email!),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("fullName", user.FullName),
            new("isActive", user.IsActive.ToString().ToLower()),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    private ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
    {
        try
        {
            var jwtKey = config["Jwt:Key"];
            if (jwtKey is null) return null;
            var parameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ValidateIssuer = true,
                ValidIssuer = config["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = config["Jwt:Audience"],
                ValidateLifetime = false // Allow expired tokens for refresh
            };
            var principal = new JwtSecurityTokenHandler().ValidateToken(token, parameters, out var securityToken);
            if (securityToken is not JwtSecurityToken jwt ||
                !jwt.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.OrdinalIgnoreCase))
                return null;
            return principal;
        }
        catch { return null; }
    }

    private async Task<RefreshToken> CreateRefreshTokenAsync(
        string userId, string ipAddress, string? deviceInfo, string? familyId = null)
    {
        var expiryDays = int.TryParse(config["Jwt:RefreshTokenExpiryDays"], out var d) ? d : 7;
        var token = new RefreshToken
        {
            UserId = userId,
            Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
            FamilyId = familyId ?? Guid.NewGuid().ToString(),
            ExpiresAt = DateTime.UtcNow.AddDays(expiryDays),
            CreatedByIp = ipAddress,
            DeviceInfo = deviceInfo
        };
        await db.RefreshTokens.AddAsync(token);
        return token;
    }

    private async Task RevokeFamilyAsync(string familyId, string ipAddress, string reason)
    {
        var family = await db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ToListAsync();
        foreach (var t in family)
        {
            t.RevokedAt = DateTime.UtcNow;
            t.RevokedByIp = ipAddress;
            t.RevokeReason = reason;
        }
    }

    private async Task WriteAuditAsync(string? userId, string? email, string action,
        string? ip, bool success, string? details = null)
    {
        await db.AuditLogs.AddAsync(new AuditLog
        {
            UserId = userId, Email = email, Action = action,
            IpAddress = ip, Success = success, Details = details
        });
    }
}
