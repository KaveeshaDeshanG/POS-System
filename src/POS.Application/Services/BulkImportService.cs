using System.Globalization;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using FluentValidation;
using Microsoft.Extensions.Caching.Memory;
using POS.Application.Common;
using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Domain.Entities;
using POS.Domain.Interfaces;

namespace POS.Application.Services;

public class BulkImportService(
    IUnitOfWork uow, IMemoryCache cache, IValidator<CreateProductDto> validator) : IBulkImportService
{
    // Bounds each AddRange+SaveChanges round trip so one bad chunk can be retried
    // row-by-row without re-processing (or losing) everything already committed.
    private const int ChunkSize = 200;

    // ── Core pipeline ───────────────────────────────────────────────────────────
    public async Task<BulkImportResultDto> ImportAsync(IReadOnlyList<BulkProductRowDto> rows)
    {
        if (rows.Count == 0)
            return new BulkImportResultDto(0, 0, 0, [], []);

        var rowErrors = new List<BulkImportRowErrorDto>();
        var categories = await LoadCategoryLookupAsync();

        // ── Pass 1: field validation + category resolution ─────────────────────
        var candidates = new List<(BulkProductRowDto Row, Product Entity)>();
        foreach (var row in rows)
        {
            var errors = new List<string>();
            var categoryId = ResolveCategoryId(row, categories, errors);

            var draft = new CreateProductDto(
                row.Name?.Trim() ?? string.Empty, row.Description, row.SKU?.Trim() ?? string.Empty,
                row.Price, row.CostPrice, row.StockQuantity, row.ReorderLevel, row.ImageUrl,
                categoryId ?? 0);

            // Skip the generic "category required" rule when category resolution already
            // reported a specific reason — avoids showing two errors for one root cause.
            errors.AddRange(validator.Validate(draft).Errors
                .Where(e => categoryId is not null || e.PropertyName != nameof(CreateProductDto.CategoryId))
                .Select(e => e.ErrorMessage));

            if (errors.Count > 0)
            {
                rowErrors.Add(new BulkImportRowErrorDto(row.RowNumber, row.SKU, errors.ToArray()));
                continue;
            }

            candidates.Add((row, new Product
            {
                Name = draft.Name.Trim(), Description = draft.Description?.Trim(),
                SKU = draft.SKU.Trim().ToUpper(),
                Price = draft.Price, CostPrice = draft.CostPrice,
                StockQuantity = draft.StockQuantity, ReorderLevel = draft.ReorderLevel,
                ImageUrl = draft.ImageUrl?.Trim(), CategoryId = categoryId!.Value
            }));
        }

        // ── Pass 2: duplicate detection — within batch, then one query against the DB ──
        var seenAtRow = new Dictionary<string, int>();
        var deduped = new List<(BulkProductRowDto Row, Product Entity)>();
        foreach (var c in candidates)
        {
            if (seenAtRow.TryGetValue(c.Entity.SKU, out var firstRow))
            {
                rowErrors.Add(new BulkImportRowErrorDto(c.Row.RowNumber, c.Row.SKU,
                    [$"Duplicate SKU '{c.Entity.SKU}' also appears at row {firstRow} in this import."]));
                continue;
            }
            seenAtRow[c.Entity.SKU] = c.Row.RowNumber;
            deduped.Add(c);
        }

        if (deduped.Count > 0)
        {
            var existingSkus = await uow.Products.GetExistingSkusAsync(deduped.Select(c => c.Entity.SKU));
            if (existingSkus.Count > 0)
            {
                var survivors = new List<(BulkProductRowDto Row, Product Entity)>();
                foreach (var c in deduped)
                {
                    if (existingSkus.Contains(c.Entity.SKU))
                        rowErrors.Add(new BulkImportRowErrorDto(c.Row.RowNumber, c.Row.SKU,
                            [$"A product with SKU '{c.Entity.SKU}' already exists."]));
                    else
                        survivors.Add(c);
                }
                deduped = survivors;
            }
        }

        // ── Pass 3: batch insert in chunks; a failed chunk falls back to per-row ──
        var created = new List<ProductDto>();
        foreach (var chunk in deduped.Chunk(ChunkSize))
        {
            try
            {
                await uow.Products.AddRangeAsync(chunk.Select(c => c.Entity));
                await uow.SaveChangesAsync();
                created.AddRange(chunk.Select(c => ProductService.ToDto(c.Entity)));
            }
            catch
            {
                uow.ClearTracking();
                foreach (var c in chunk)
                {
                    try
                    {
                        await uow.Products.AddAsync(c.Entity);
                        await uow.SaveChangesAsync();
                        created.Add(ProductService.ToDto(c.Entity));
                    }
                    catch (Exception rowEx)
                    {
                        uow.ClearTracking();
                        rowErrors.Add(new BulkImportRowErrorDto(c.Row.RowNumber, c.Row.SKU,
                            [$"Insert failed: {rowEx.Message}"]));
                    }
                }
            }
        }

        if (created.Count > 0)
            cache.InvalidateDashboard();

        return new BulkImportResultDto(
            rows.Count, created.Count, rowErrors.Count, created,
            rowErrors.OrderBy(e => e.RowNumber));
    }

    // ── CSV adapter ─────────────────────────────────────────────────────────────
    public async Task<BulkImportResultDto> ImportFromCsvAsync(Stream csvStream)
    {
        using var reader = new StreamReader(csvStream);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated = null,
            MissingFieldFound = null,
            BadDataFound = null
        });

        var rawRows = new List<(int RowNumber, Dictionary<string, string?> Fields)>();
        if (!await csv.ReadAsync() || !csv.ReadHeader())
            return new BulkImportResultDto(0, 0, 0, [], []);

        var headers = csv.HeaderRecord ?? [];
        var rowNumber = 1;
        while (await csv.ReadAsync())
        {
            rowNumber++;
            var fields = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var h in headers) fields[h] = csv.GetField(h);
            rawRows.Add((rowNumber, fields));
        }

        return await ImportRawRowsAsync(rawRows);
    }

    // ── Excel adapter ───────────────────────────────────────────────────────────
    public async Task<BulkImportResultDto> ImportFromExcelAsync(Stream excelStream)
    {
        using var workbook = new XLWorkbook(excelStream);
        var sheet = workbook.Worksheets.First();
        var usedRange = sheet.RangeUsed();
        if (usedRange is null)
            return new BulkImportResultDto(0, 0, 0, [], []);

        var headers = usedRange.FirstRow().Cells().Select(c => c.GetString().Trim()).ToList();

        var rawRows = new List<(int RowNumber, Dictionary<string, string?> Fields)>();
        foreach (var row in usedRange.RowsUsed().Skip(1))
        {
            var fields = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < headers.Count; i++)
            {
                var cell = row.Cell(i + 1);
                fields[headers[i]] = cell.IsEmpty() ? null : cell.GetString();
            }
            rawRows.Add((row.RowNumber(), fields));
        }

        return await ImportRawRowsAsync(rawRows);
    }

    // ── Shared raw-row parsing (CSV and Excel both funnel through here) ─────────
    private async Task<BulkImportResultDto> ImportRawRowsAsync(
        List<(int RowNumber, Dictionary<string, string?> Fields)> rawRows)
    {
        var rows = new List<BulkProductRowDto>();
        var parseErrors = new List<BulkImportRowErrorDto>();

        foreach (var (rowNumber, fields) in rawRows)
        {
            if (fields.Values.All(v => string.IsNullOrWhiteSpace(v))) continue; // skip blank rows

            var errors = new List<string>();
            var sku = GetField(fields, "SKU") ?? GetField(fields, "Barcode");
            var price = ParseDecimal(fields, "Price", errors);
            var costPrice = ParseDecimal(fields, "CostPrice", errors, required: false) ?? 0;
            var stock = ParseInt(fields, "StockQuantity", errors, required: false) ?? 0;
            var reorder = ParseInt(fields, "ReorderLevel", errors, required: false) ?? 10;

            var categoryIdRaw = GetField(fields, "CategoryId");
            int? categoryId = null;
            if (!string.IsNullOrWhiteSpace(categoryIdRaw))
            {
                if (int.TryParse(categoryIdRaw, out var cid)) categoryId = cid;
                else errors.Add($"CategoryId '{categoryIdRaw}' is not a valid number.");
            }

            if (errors.Count > 0)
            {
                parseErrors.Add(new BulkImportRowErrorDto(rowNumber, sku, errors.ToArray()));
                continue;
            }

            rows.Add(new BulkProductRowDto(
                rowNumber, GetField(fields, "Name") ?? string.Empty, GetField(fields, "Description"),
                sku ?? string.Empty, price ?? 0, costPrice, stock, reorder,
                GetField(fields, "ImageUrl"), categoryId,
                GetField(fields, "Category") ?? GetField(fields, "CategoryName")));
        }

        var result = await ImportAsync(rows);
        return result with
        {
            TotalRows = result.TotalRows + parseErrors.Count,
            FailureCount = result.FailureCount + parseErrors.Count,
            RowErrors = result.RowErrors.Concat(parseErrors).OrderBy(e => e.RowNumber)
        };
    }

    private static string? GetField(Dictionary<string, string?> fields, string key)
        => fields.TryGetValue(key, out var v) ? v?.Trim() : null;

    private static decimal? ParseDecimal(
        Dictionary<string, string?> fields, string key, List<string> errors, bool required = true)
    {
        var raw = GetField(fields, key);
        if (string.IsNullOrWhiteSpace(raw))
        {
            if (required) errors.Add($"{key} is required.");
            return null;
        }
        if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var value)) return value;
        errors.Add($"{key} value '{raw}' is not a valid number.");
        return null;
    }

    private static int? ParseInt(
        Dictionary<string, string?> fields, string key, List<string> errors, bool required = true)
    {
        var raw = GetField(fields, key);
        if (string.IsNullOrWhiteSpace(raw))
        {
            if (required) errors.Add($"{key} is required.");
            return null;
        }
        if (int.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var value)) return value;
        errors.Add($"{key} value '{raw}' is not a valid integer.");
        return null;
    }

    // ── Category resolution ──────────────────────────────────────────────────────
    private async Task<CategoryLookup> LoadCategoryLookupAsync()
    {
        var all = (await uow.Categories.GetAllAsync()).Where(c => c.IsActive).ToList();
        var byId = all.Select(c => c.Id).ToHashSet();
        var byName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in all) byName[c.Name.Trim()] = c.Id;
        return new CategoryLookup(byId, byName);
    }

    private static int? ResolveCategoryId(BulkProductRowDto row, CategoryLookup lookup, List<string> errors)
    {
        if (row.CategoryId is int id && id > 0)
        {
            if (lookup.ById.Contains(id)) return id;
            errors.Add($"Category ID {id} does not exist.");
            return null;
        }
        if (!string.IsNullOrWhiteSpace(row.CategoryName))
        {
            if (lookup.ByName.TryGetValue(row.CategoryName.Trim(), out var resolved)) return resolved;
            errors.Add($"Category '{row.CategoryName}' does not exist.");
            return null;
        }
        errors.Add("Category is required (CategoryId or Category name).");
        return null;
    }

    private record CategoryLookup(HashSet<int> ById, Dictionary<string, int> ByName);
}
