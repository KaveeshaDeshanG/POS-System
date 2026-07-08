namespace POS.Application.DTOs;

// ── Request DTOs ──────────────────────────────────────────────────────────
public record LoginDto(string Email, string Password, string? DeviceInfo = null);

public record RegisterDto(string FullName, string Email, string Password, string Role);

public record RefreshTokenRequestDto(string AccessToken, string RefreshToken);

public record RevokeTokenDto(string RefreshToken);

public record ChangePasswordDto(string CurrentPassword, string NewPassword);

public record UpdateProfileDto(string FullName);

// ── Response DTOs ─────────────────────────────────────────────────────────
public record AuthResponseDto(
    string AccessToken,
    string RefreshToken,
    string UserId,
    string Email,
    string FullName,
    List<string> Roles,
    DateTime AccessTokenExpires,
    DateTime RefreshTokenExpires);

public record TokenResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpires,
    DateTime RefreshTokenExpires);

public record ProfileDto(
    string UserId,
    string FullName,
    string Email,
    List<string> Roles,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    string? LastLoginIp);
