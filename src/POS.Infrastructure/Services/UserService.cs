using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Infrastructure.Data;
using POS.Infrastructure.Identity;

namespace POS.Infrastructure.Services;

public class UserService(UserManager<AppUser> userManager, AppDbContext db) : IUserService
{
    public async Task<IEnumerable<UserSummaryDto>> GetAllAsync()
    {
        var users = await userManager.Users.OrderBy(u => u.FullName).ToListAsync();
        var result = new List<UserSummaryDto>();
        foreach (var u in users)
        {
            var roles = await userManager.GetRolesAsync(u);
            result.Add(new UserSummaryDto(u.Id, u.FullName, u.Email!, roles.FirstOrDefault() ?? "",
                u.IsActive, u.CreatedAt, u.LastLoginAt));
        }
        return result;
    }

    public async Task<UserDto?> GetByIdAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return null;

        var roles = await userManager.GetRolesAsync(user);
        var activeSessions = await db.RefreshTokens
            .CountAsync(t => t.UserId == id && t.RevokedAt == null && t.ExpiresAt > DateTime.UtcNow);

        return new UserDto(user.Id, user.FullName, user.Email!, roles.ToList(),
            user.IsActive, user.CreatedAt, user.LastLoginAt, user.LastLoginIp, activeSessions);
    }

    public async Task<(bool Success, string[] Errors)> CreateAsync(CreateUserDto dto)
    {
        if (await userManager.FindByEmailAsync(dto.Email) is not null)
            return (false, ["A user with this email already exists."]);

        var user = new AppUser
        {
            FullName = dto.FullName, Email = dto.Email,
            UserName = dto.Email, EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return (false, result.Errors.Select(e => e.Description).ToArray());

        var role = dto.Role is "Admin" or "Cashier" ? dto.Role : "Cashier";
        await userManager.AddToRoleAsync(user, role);
        return (true, []);
    }

    public async Task<bool> UpdateAsync(string id, UpdateUserDto dto)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return false;
        user.FullName = dto.FullName;
        user.IsActive = dto.IsActive;
        var result = await userManager.UpdateAsync(user);
        return result.Succeeded;
    }

    public async Task<bool> ChangeRoleAsync(string id, ChangeUserRoleDto dto)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return false;
        if (dto.Role is not ("Admin" or "Cashier")) return false;

        var currentRoles = await userManager.GetRolesAsync(user);
        await userManager.RemoveFromRolesAsync(user, currentRoles);
        var result = await userManager.AddToRoleAsync(user, dto.Role);
        return result.Succeeded;
    }

    public async Task<(bool Success, string[] Errors)> ResetPasswordAsync(string id, AdminResetPasswordDto dto)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return (false, ["User not found."]);

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, dto.NewPassword);

        if (!result.Succeeded)
            return (false, result.Errors.Select(e => e.Description).ToArray());

        // Revoke all sessions after admin password reset
        var tokens = await db.RefreshTokens
            .Where(t => t.UserId == id && t.RevokedAt == null)
            .ToListAsync();
        foreach (var t in tokens) { t.RevokedAt = DateTime.UtcNow; t.RevokeReason = "Admin password reset"; }
        await db.SaveChangesAsync();

        return (true, []);
    }

    public async Task<bool> ToggleActiveAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return false;
        user.IsActive = !user.IsActive;
        var result = await userManager.UpdateAsync(user);
        return result.Succeeded;
    }
}
