namespace POS.Application.DTOs;

public record AiPromptAnalysisRequestDto(string Prompt);

public record AiPreviewProductDto(
    string  Name,
    string  SKU,
    string  Barcode,
    int     CategoryId,
    string  CategoryName,
    decimal PurchasePrice,
    decimal SellingPrice,
    int     StockQuantity,
    int     ReorderLevel,
    string  Unit,
    string  Status,
    string? Description);

public record AiPromptAnalysisResultDto(
    bool    Success,
    string[] Errors,
    string? ResolvedCategoryName,
    int     RequestedQuantity,
    IEnumerable<AiPreviewProductDto> PreviewProducts);

public record AiConfirmGenerationRequestDto(string Prompt, List<AiPreviewProductDto> Products);

public record AiGenerationSaveResultDto(
    int TotalRequested,
    int SuccessCount,
    int FailureCount,
    IEnumerable<BulkImportRowErrorDto> RowErrors);
