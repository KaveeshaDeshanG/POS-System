namespace POS.Application.DTOs;

public record ProductSeedResultDto(
    int TotalGenerated,
    int SuccessCount,
    int FailureCount,
    IReadOnlyDictionary<string, int> GeneratedPerCategory,
    IEnumerable<BulkImportRowErrorDto> RowErrors);
