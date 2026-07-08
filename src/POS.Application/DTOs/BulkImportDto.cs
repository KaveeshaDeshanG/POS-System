namespace POS.Application.DTOs;

// ── Parsed row, format-agnostic (fed by JSON body, CSV, or Excel readers) ──────
public record BulkProductRowDto(
    int     RowNumber,
    string  Name,
    string? Description,
    string  SKU,
    decimal Price,
    decimal CostPrice,
    int     StockQuantity,
    int     ReorderLevel,
    string? ImageUrl,
    int?    CategoryId,
    string? CategoryName);

public record BulkImportRowErrorDto(
    int      RowNumber,
    string?  SKU,
    string[] Errors);

public record BulkImportResultDto(
    int TotalRows,
    int SuccessCount,
    int FailureCount,
    IEnumerable<ProductDto> CreatedProducts,
    IEnumerable<BulkImportRowErrorDto> RowErrors);
