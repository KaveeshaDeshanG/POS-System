using POS.Application.DTOs;

namespace POS.Application.Interfaces;

public interface IProductSeederService
{
    // Ensures the standard example categories exist, then tops every category
    // up to a per-run target within [minPerCategory, maxPerCategory] (skipping
    // categories already at/above target) until the overall total lands in
    // 200-500 products. Safe to call repeatedly — never creates duplicates.
    Task<ProductSeedResultDto> SeedSampleDataAsync(int minPerCategory = 20, int maxPerCategory = 50);
}
