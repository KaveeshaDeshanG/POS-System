namespace POS.Application.DTOs;

public record UserDto(
    string Id,
    string FullName,
    string Email,
    List<string> Roles,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    string? LastLoginIp,
    int ActiveSessionCount);

public record UserSummaryDto(
    string Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt);

public record CreateUserDto(string FullName, string Email, string Password, string Role);

public record UpdateUserDto(string FullName, bool IsActive);

public record ChangeUserRoleDto(string Role);

public record AdminResetPasswordDto(string NewPassword);
