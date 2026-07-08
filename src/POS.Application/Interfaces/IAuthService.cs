using POS.Application.DTOs;

namespace POS.Application.Interfaces;

public interface IAuthService
{
    Task<(AuthResponseDto? Response, string? Error)> LoginAsync(LoginDto dto, string ipAddress);
    Task<(bool Success, string[] Errors)> RegisterAsync(RegisterDto dto);
    Task<(TokenResponseDto? Response, string? Error)> RefreshTokenAsync(RefreshTokenRequestDto dto, string ipAddress);
    Task<bool> RevokeTokenAsync(string refreshToken, string userId, string ipAddress);
    Task<bool> RevokeAllUserTokensAsync(string userId, string ipAddress);
    Task<bool> ChangePasswordAsync(string userId, ChangePasswordDto dto);
    Task<bool> UpdateProfileAsync(string userId, UpdateProfileDto dto);
    Task<ProfileDto?> GetProfileAsync(string userId);
}
