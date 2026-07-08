using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Domain.Entities;
using POS.Domain.Interfaces;

namespace POS.Application.Services;

public class AiProductAssistantService(IUnitOfWork uow, IBulkImportService bulkImportService)
    : IAiProductAssistantService
{
    private const int MinQuantity = 1;
    private const int MaxQuantity = 500;

    public async Task<AiPromptAnalysisResultDto> AnalyzePromptAsync(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return new AiPromptAnalysisResultDto(false, ["Prompt cannot be empty."], null, 0, []);

        var parsed = ProductPromptParser.Parse(prompt);

        if (parsed.Quantity < MinQuantity || parsed.Quantity > MaxQuantity)
            return new AiPromptAnalysisResultDto(false,
                [$"Requested quantity ({parsed.Quantity}) must be between {MinQuantity} and {MaxQuantity}."],
                null, parsed.Quantity, []);

        var categories = (await uow.Categories.GetAllAsync()).Where(c => c.IsActive).ToList();
        var category = ProductPromptParser.ResolveCategory(parsed.CategoryPhrase, categories);

        if (category is null)
        {
            var available = categories.Count > 0
                ? string.Join(", ", categories.Select(c => c.Name).OrderBy(n => n))
                : "(no categories exist yet)";
            return new AiPromptAnalysisResultDto(false,
                [$"Could not match '{parsed.CategoryPhrase}' to an existing category. Available categories: {available}."],
                null, parsed.Quantity, []);
        }

        var archetype = ProductArchetypeCatalog.Resolve(category.Name);
        if (parsed.MinPrice.HasValue && parsed.MaxPrice.HasValue)
            archetype = archetype with { MinPrice = parsed.MinPrice.Value, MaxPrice = parsed.MaxPrice.Value };
        if (parsed.StockQuantity.HasValue)
            archetype = archetype with { MinStock = parsed.StockQuantity.Value, MaxStock = parsed.StockQuantity.Value };

        var existingProducts = (await uow.Products.GetAllAsync()).ToList();
        var usedNames = existingProducts.Select(p => p.Name.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var usedSkus = existingProducts.Select(p => p.SKU).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var rowNumber = 0;
        var rows = ProductSeederService.GenerateRowsForCategory(
            category, archetype, parsed.Quantity, usedNames, usedSkus, ref rowNumber);

        var preview = rows.Select(r => new AiPreviewProductDto(
            r.Name, r.SKU, r.SKU, category.Id, category.Name,
            r.CostPrice, r.Price, r.StockQuantity, r.ReorderLevel,
            InferUnit(r.Name), "Active", r.Description));

        return new AiPromptAnalysisResultDto(true, [], category.Name, parsed.Quantity, preview);
    }

    public async Task<AiGenerationSaveResultDto> ConfirmAndSaveAsync(
        string adminUserId, string? adminEmail, AiConfirmGenerationRequestDto request)
    {
        var rows = request.Products.Select((p, i) => new BulkProductRowDto(
            i + 1, p.Name, p.Description, p.SKU, p.SellingPrice, p.PurchasePrice,
            p.StockQuantity, p.ReorderLevel, null, p.CategoryId, null)).ToList();

        var result = rows.Count == 0
            ? new BulkImportResultDto(0, 0, 0, [], [])
            : await bulkImportService.ImportAsync(rows);

        await uow.AuditLogs.AddAsync(new AuditLog
        {
            UserId = adminUserId,
            Email = adminEmail,
            Action = "AI_PRODUCT_GENERATION",
            Success = result.FailureCount == 0,
            Details = $"Prompt: \"{request.Prompt}\" | Requested: {rows.Count} | Saved: {result.SuccessCount} | Failed: {result.FailureCount}"
        });
        await uow.SaveChangesAsync();

        return new AiGenerationSaveResultDto(rows.Count, result.SuccessCount, result.FailureCount, result.RowErrors);
    }

    private static string InferUnit(string name)
    {
        if (name.Contains("ml", StringComparison.OrdinalIgnoreCase)) return "ml";
        if (name.Contains("kg", StringComparison.OrdinalIgnoreCase)) return "kg";
        if (System.Text.RegularExpressions.Regex.IsMatch(name, @"\b\d+L\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return "L";
        if (System.Text.RegularExpressions.Regex.IsMatch(name, @"\b\d+g\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return "g";
        if (System.Text.RegularExpressions.Regex.IsMatch(name, @"\bTablets?\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return "tablets";
        return "pcs";
    }
}
