namespace POS.Application.DTOs;

public record CategoryDto(
    int       Id,
    string    Name,
    string?   Description,
    string    Slug,
    bool      IsActive,
    int       ActiveProductCount,
    int       TotalProductCount,
    DateTime  CreatedAt,
    DateTime? UpdatedAt);

public record CategorySummaryDto(int Id, string Name, bool IsActive, int ActiveProductCount);

public record CreateCategoryDto(string Name, string? Description);

public record UpdateCategoryDto(string Name, string? Description, bool IsActive);
