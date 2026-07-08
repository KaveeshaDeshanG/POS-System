using POS.Application.DTOs;

namespace POS.Application.Interfaces;

public interface ICategoryService
{
    Task<IEnumerable<CategoryDto>>        GetAllAsync(bool includeInactive = false);
    Task<IEnumerable<CategorySummaryDto>> GetSummariesAsync();
    Task<CategoryDto?>                    GetByIdAsync(int id);
    Task<(CategoryDto? Category, string[] Errors)> CreateAsync(CreateCategoryDto dto);
    Task<(CategoryDto? Category, string[] Errors)> UpdateAsync(int id, UpdateCategoryDto dto);
    Task<(bool Success, string[] Errors)> DeleteAsync(int id);
}
