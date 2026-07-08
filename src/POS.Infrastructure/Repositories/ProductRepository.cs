using Microsoft.EntityFrameworkCore;
using POS.Domain.Common;
using POS.Domain.Entities;
using POS.Domain.Interfaces;
using POS.Infrastructure.Data;

namespace POS.Infrastructure.Repositories;

public class ProductRepository(AppDbContext context)
    : Repository<Product>(context), IProductRepository
{
    private IQueryable<Product> WithCategory =>
        context.Products.Include(p => p.Category);

    // ── IProductRepository implementation ─────────────────────────────────────
    public IQueryable<Product> GetQueryable() => context.Products.AsQueryable();

    public async Task<Product?> GetBySkuAsync(string sku)
        => await WithCategory.FirstOrDefaultAsync(p =>
            p.SKU == sku.Trim().ToUpper() && p.IsActive);

    public async Task<bool> ExistsBySkuAsync(string sku, int? excludeId = null)
    {
        var upper = sku.Trim().ToUpper();
        return await context.Products.AnyAsync(p =>
            p.SKU == upper && (excludeId == null || p.Id != excludeId));
    }

    public async Task<HashSet<string>> GetExistingSkusAsync(IEnumerable<string> skus)
    {
        var normalized = skus.Select(s => s.Trim().ToUpper()).Distinct().ToList();
        var existing = await context.Products
            .Where(p => normalized.Contains(p.SKU))
            .Select(p => p.SKU)
            .ToListAsync();
        return existing.ToHashSet();
    }

    public async Task<IEnumerable<Product>> GetLowStockAsync()
        => await WithCategory
            .Where(p => p.IsActive && p.StockQuantity <= p.ReorderLevel)
            .OrderBy(p => p.StockQuantity)
            .ToListAsync();

    public async Task<IEnumerable<Product>> GetByCategoryAsync(int categoryId)
        => await WithCategory
            .Where(p => p.CategoryId == categoryId && p.IsActive)
            .OrderBy(p => p.Name)
            .ToListAsync();

    public async Task<PagedResult<Product>> GetPagedAsync(
        ProductQuery query, CancellationToken ct = default)
    {
        var q = WithCategory.AsQueryable();

        // ── Filters ────────────────────────────────────────────────────────────
        if (!query.IncludeInactive)
            q = q.Where(p => p.IsActive);

        if (query.CategoryId.HasValue)
            q = q.Where(p => p.CategoryId == query.CategoryId.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.SKU.ToLower().Contains(term) ||
                (p.Description != null && p.Description.ToLower().Contains(term)));
        }

        q = query.StockFilter switch
        {
            StockFilter.InStock    => q.Where(p => p.StockQuantity > p.ReorderLevel),
            StockFilter.LowStock   => q.Where(p => p.StockQuantity > 0 && p.StockQuantity <= p.ReorderLevel),
            StockFilter.OutOfStock => q.Where(p => p.StockQuantity == 0),
            _                      => q
        };

        // ── Sort ────────────────────────────────────────────────────────────────
        q = (query.SortBy, query.SortDescending) switch
        {
            (ProductSortBy.Name,      false) => q.OrderBy(p => p.Name),
            (ProductSortBy.Name,      true)  => q.OrderByDescending(p => p.Name),
            (ProductSortBy.SKU,       false) => q.OrderBy(p => p.SKU),
            (ProductSortBy.SKU,       true)  => q.OrderByDescending(p => p.SKU),
            (ProductSortBy.Price,     false) => q.OrderBy(p => p.Price),
            (ProductSortBy.Price,     true)  => q.OrderByDescending(p => p.Price),
            (ProductSortBy.CostPrice, false) => q.OrderBy(p => p.CostPrice),
            (ProductSortBy.CostPrice, true)  => q.OrderByDescending(p => p.CostPrice),
            (ProductSortBy.Stock,     false) => q.OrderBy(p => p.StockQuantity),
            (ProductSortBy.Stock,     true)  => q.OrderByDescending(p => p.StockQuantity),
            (ProductSortBy.Category,  false) => q.OrderBy(p => p.Category.Name).ThenBy(p => p.Name),
            (ProductSortBy.Category,  true)  => q.OrderByDescending(p => p.Category.Name).ThenBy(p => p.Name),
            (ProductSortBy.CreatedAt, false) => q.OrderBy(p => p.CreatedAt),
            (ProductSortBy.CreatedAt, true)  => q.OrderByDescending(p => p.CreatedAt),
            _                                => q.OrderBy(p => p.Name)
        };

        // ── Count + page ───────────────────────────────────────────────────────
        var total      = await q.CountAsync(ct);
        var page       = Math.Max(1, query.Page);
        var pageSize   = Math.Clamp(query.PageSize, 1, 1000);
        var totalPages = total == 0 ? 1 : (int)Math.Ceiling(total / (double)pageSize);
        page           = Math.Min(page, totalPages);

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<Product>(
            items, total, page, pageSize, totalPages,
            page > 1, page < totalPages);
    }
}
