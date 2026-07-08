using POS.Domain.Common;

namespace POS.Application.DTOs;

// ── Core DTOs ─────────────────────────────────────────────────────────────────
public record ProductDto(
    int     Id,
    string  Name,
    string? Description,
    string  SKU,
    decimal Price,
    decimal CostPrice,
    decimal Margin,
    int     StockQuantity,
    int     ReorderLevel,
    string? ImageUrl,
    int     CategoryId,
    string  CategoryName,
    bool    IsActive,
    string  StockStatus,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record CreateProductDto(
    string  Name,
    string? Description,
    string  SKU,
    decimal Price,
    decimal CostPrice,
    int     StockQuantity,
    int     ReorderLevel,
    string? ImageUrl,
    int     CategoryId);

public record UpdateProductDto(
    string  Name,
    string? Description,
    string  SKU,
    decimal Price,
    decimal CostPrice,
    int     ReorderLevel,
    string? ImageUrl,
    int     CategoryId,
    bool    IsActive);

// ── Pagination request (mirrors ProductQuery) ─────────────────────────────────
public record ProductPageRequestDto(
    string?       Search          = null,
    int?          CategoryId      = null,
    bool          IncludeInactive = false,
    string        StockFilter     = "All",
    string        SortBy          = "Name",
    bool          SortDescending  = false,
    int           Page            = 1,
    int           PageSize        = 10);

// ── Paginated response ────────────────────────────────────────────────────────
public record PagedProductsDto(
    IEnumerable<ProductDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages,
    bool HasPrevious,
    bool HasNext);
