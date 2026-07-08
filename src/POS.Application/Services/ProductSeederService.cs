using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Domain.Entities;
using POS.Domain.Interfaces;

namespace POS.Application.Services;

public class ProductSeederService(IUnitOfWork uow, IBulkImportService bulkImportService) : IProductSeederService
{
    public async Task<ProductSeedResultDto> SeedSampleDataAsync(int minPerCategory = 20, int maxPerCategory = 50)
    {
        await EnsureStandardCategoriesExistAsync();

        var categories = (await uow.Categories.GetAllAsync()).Where(c => c.IsActive).ToList();
        if (categories.Count == 0)
            return new ProductSeedResultDto(0, 0, 0, new Dictionary<string, int>(), []);

        var targets = DistributeTargets(categories.Count, minPerCategory, maxPerCategory);

        // GetAllAsync is unpaginated — unlike GetPagedAsync, it won't silently
        // truncate once the catalog grows past a page-size limit.
        var allProducts = (await uow.Products.GetAllAsync()).ToList();
        var usedNames = allProducts.Select(p => p.Name.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var usedSkus = allProducts.Select(p => p.SKU).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var countByCategory = allProducts
            .GroupBy(p => p.CategoryId)
            .ToDictionary(g => g.Key, g => g.Count());

        var rows = new List<BulkProductRowDto>();
        var generatedPerCategory = new Dictionary<string, int>();
        var rowNumber = 0;

        for (var i = 0; i < categories.Count; i++)
        {
            var category = categories[i];
            var currentCount = countByCategory.GetValueOrDefault(category.Id);
            var toGenerate = Math.Max(0, targets[i] - currentCount);
            var archetype = ProductArchetypeCatalog.Resolve(category.Name);

            var generated = GenerateRowsForCategory(category, archetype, toGenerate, usedNames, usedSkus, ref rowNumber);
            rows.AddRange(generated);
            generatedPerCategory[category.Name] = generated.Count;
        }

        if (rows.Count == 0)
            return new ProductSeedResultDto(0, 0, 0, generatedPerCategory, []);

        var importResult = await bulkImportService.ImportAsync(rows);
        return new ProductSeedResultDto(
            rows.Count, importResult.SuccessCount, importResult.FailureCount,
            generatedPerCategory, importResult.RowErrors);
    }

    private async Task EnsureStandardCategoriesExistAsync()
    {
        var existing = (await uow.Categories.GetAllAsync())
            .Select(c => c.Name.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = ProductArchetypeCatalog.StandardCategories.Where(n => !existing.Contains(n)).ToList();
        if (missing.Count == 0) return;

        foreach (var name in missing)
            await uow.Categories.AddAsync(new Category { Name = name, Description = $"{name} products" });

        await uow.SaveChangesAsync();
    }

    // Spreads a randomly chosen overall total (clamped to what's actually
    // achievable within [min,max] per category) across all categories.
    private static int[] DistributeTargets(int categoryCount, int min, int max)
    {
        var minTotal = categoryCount * min;
        var maxTotal = categoryCount * max;
        var lowerBound = Math.Min(Math.Max(200, minTotal), maxTotal);
        var upperBound = Math.Min(500, maxTotal);
        if (upperBound < lowerBound) upperBound = lowerBound;
        var overallTarget = Random.Shared.Next(lowerBound, upperBound + 1);

        var targets = Enumerable.Repeat(min, categoryCount).ToArray();
        var remaining = overallTarget - min * categoryCount;
        var order = Enumerable.Range(0, categoryCount).OrderBy(_ => Random.Shared.Next()).ToArray();

        while (remaining > 0)
        {
            var placedAny = false;
            foreach (var idx in order)
            {
                if (targets[idx] >= max) continue;
                var room = max - targets[idx];
                var add = Math.Min(remaining, Random.Shared.Next(1, room + 1));
                targets[idx] += add;
                remaining -= add;
                placedAny = true;
                if (remaining <= 0) break;
            }
            if (!placedAny) break;
        }

        return targets;
    }

    // internal: also reused by AiProductAssistantService for single-category, on-demand generation
    internal static List<BulkProductRowDto> GenerateRowsForCategory(
        Category category, ProductArchetype archetype, int count,
        HashSet<string> usedNames, HashSet<string> usedSkus, ref int rowNumber)
    {
        var results = new List<BulkProductRowDto>();
        if (count <= 0) return results;

        var combos = new List<string>();
        foreach (var baseName in archetype.BaseNames)
        {
            combos.Add(baseName);
            foreach (var variant in archetype.Variants)
                combos.Add($"{baseName} {variant}");
        }
        combos = combos.Distinct().OrderBy(_ => Random.Shared.Next()).ToList();

        var skuPrefix = BuildSkuPrefix(category.Name);
        var comboIndex = 0;
        var overflowSuffix = 1;

        while (results.Count < count)
        {
            string name;
            if (comboIndex < combos.Count)
                name = combos[comboIndex++];
            else
                name = $"{archetype.BaseNames[Random.Shared.Next(archetype.BaseNames.Length)]} #{overflowSuffix++}";

            if (!usedNames.Add(name)) continue;

            var sku = GenerateUniqueSku(skuPrefix, usedSkus);
            var price = Math.Round(archetype.MinPrice + (decimal)Random.Shared.NextDouble() * (archetype.MaxPrice - archetype.MinPrice), 2);
            var margin = archetype.MinMargin + (decimal)Random.Shared.NextDouble() * (archetype.MaxMargin - archetype.MinMargin);
            var costPrice = Math.Round(price * (1 - margin), 2);
            var stock = Random.Shared.Next(archetype.MinStock, archetype.MaxStock + 1);
            var reorder = Random.Shared.Next(archetype.MinReorder, archetype.MaxReorder + 1);

            results.Add(new BulkProductRowDto(
                ++rowNumber, name, $"{name} — {category.Name}", sku,
                price, costPrice, stock, reorder, null, category.Id, null));
        }

        return results;
    }

    private static string BuildSkuPrefix(string categoryName)
    {
        var letters = new string(categoryName.Where(char.IsLetter).ToArray()).ToUpperInvariant();
        if (letters.Length >= 3) return letters[..Math.Min(4, letters.Length)];
        return letters.PadRight(3, 'X');
    }

    private static string GenerateUniqueSku(string prefix, HashSet<string> usedSkus)
    {
        for (var attempt = 0; attempt < 30; attempt++)
        {
            var candidate = $"{prefix}-{Random.Shared.Next(1000, 99999)}";
            if (usedSkus.Add(candidate)) return candidate;
        }
        var fallback = $"{prefix}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        usedSkus.Add(fallback);
        return fallback;
    }
}
