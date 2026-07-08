using POS.Application.DTOs;

namespace POS.Application.Interfaces;

public interface IUserService
{
    Task<IEnumerable<UserSummaryDto>> GetAllAsync();
    Task<UserDto?> GetByIdAsync(string id);
    Task<(bool Success, string[] Errors)> CreateAsync(CreateUserDto dto);
    Task<bool> UpdateAsync(string id, UpdateUserDto dto);
    Task<bool> ChangeRoleAsync(string id, ChangeUserRoleDto dto);
    Task<(bool Success, string[] Errors)> ResetPasswordAsync(string id, AdminResetPasswordDto dto);
    Task<bool> ToggleActiveAsync(string id);
}
