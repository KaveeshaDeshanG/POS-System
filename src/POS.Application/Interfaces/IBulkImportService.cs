using POS.Application.DTOs;

namespace POS.Application.Interfaces;

public interface IBulkImportService
{
    // Core pipeline — validates, de-duplicates, and batch-inserts already-parsed rows.
    Task<BulkImportResultDto> ImportAsync(IReadOnlyList<BulkProductRowDto> rows);

    // Format adapters — parse the file into rows, then delegate to ImportAsync.
    Task<BulkImportResultDto> ImportFromCsvAsync(Stream csvStream);
    Task<BulkImportResultDto> ImportFromExcelAsync(Stream excelStream);
}
