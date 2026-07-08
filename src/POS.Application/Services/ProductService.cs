using Microsoft.Extensions.Caching.Memory;
using POS.Application.Common;
using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Domain.Common;
using POS.Domain.Entities;
using POS.Domain.Interfaces;

namespace POS.Application.Services;

public class ProductService(IUnitOfWork uow, IMemoryCache cache) : IProductService
{
    // ── Mapping (internal: reused by BulkImportService) ───────────────────────
    internal static ProductDto ToDto(Product p)
    {
        var stockStatus = p.StockQuantity == 0 ? "OutOfStock"
            : p.StockQuantity <= p.ReorderLevel ? "LowStock"
            : "InStock";

        var margin = p.Price > 0
            ? Math.Round((p.Price - p.CostPrice) / p.Price * 100, 1)
            : 0;

        return new ProductDto(
            p.Id, p.Name, p.Description, p.SKU,
            p.Price, p.CostPrice, margin,
            p.StockQuantity, p.ReorderLevel, p.ImageUrl,
            p.CategoryId, p.Category?.Name ?? string.Empty,
            p.IsActive, stockStatus, p.CreatedAt, p.UpdatedAt);
    }

    // ── Paginated query (all server-side) ─────────────────────────────────────
    public async Task<PagedProductsDto> GetPagedAsync(ProductPageRequestDto req)
    {
        var stockFilter = Enum.TryParse<StockFilter>(req.StockFilter, true, out var sf) ? sf : StockFilter.All;
        var sortBy      = Enum.TryParse<ProductSortBy>(req.SortBy, true, out var sb) ? sb : ProductSortBy.Name;

        var query = new ProductQuery(
            req.Search, req.CategoryId, req.IncludeInactive,
            stockFilter, sortBy, req.SortDescending,
            Math.Max(1, req.Page), Math.Clamp(req.PageSize, 1, 100));

        var paged = await uow.Products.GetPagedAsync(query);

        var items = paged.Items.Select(ToDto);
        return new PagedProductsDto(items, paged.TotalCount, paged.Page,
            paged.PageSize, paged.TotalPages, paged.HasPrevious, paged.HasNext);
    }

    // ── Simple lookups ────────────────────────────────────────────────────────
    public async Task<ProductDto?> GetByIdAsync(int id)
    {
        var p = await uow.Products.GetByIdAsync(id);
        return p is null ? null : ToDto(p);
    }

    public async Task<IEnumerable<ProductDto>> SearchAsync(string query)
    {
        var q = query.Trim().ToLower();
        if (string.IsNullOrEmpty(q)) return [];
        var results = await uow.Products.GetPagedAsync(
            new ProductQuery(Search: q, PageSize: 50));
        return results.Items.Select(ToDto);
    }

    public async Task<IEnumerable<ProductDto>> GetLowStockAsync()
        => (await uow.Products.GetLowStockAsync()).Select(ToDto);

    public async Task<IEnumerable<ProductDto>> GetByCategoryAsync(int categoryId)
        => (await uow.Products.GetByCategoryAsync(categoryId)).Select(ToDto);

    public async Task<IEnumerable<ProductDto>> GetAllAsync(bool includeInactive = false)
    {
        var paged = await uow.Products.GetPagedAsync(
            new ProductQuery(IncludeInactive: includeInactive, PageSize: 1000));
        return paged.Items.Select(ToDto);
    }

    // ── Mutations ─────────────────────────────────────────────────────────────
    public async Task<(ProductDto? Product, string[] Errors)> CreateAsync(CreateProductDto dto)
    {
        if (await uow.Products.ExistsBySkuAsync(dto.SKU))
            return (null, [$"A product with SKU '{dto.SKU}' already exists."]);

        var entity = new Product
        {
            Name = dto.Name.Trim(), Description = dto.Description?.Trim(),
            SKU = dto.SKU.Trim().ToUpper(),
            Price = dto.Price, CostPrice = dto.CostPrice,
            StockQuantity = dto.StockQuantity, ReorderLevel = dto.ReorderLevel,
            ImageUrl = dto.ImageUrl?.Trim(), CategoryId = dto.CategoryId
        };

        await uow.Products.AddAsync(entity);
        await uow.SaveChangesAsync();
        cache.InvalidateDashboard();
        return (ToDto(entity), []);
    }

    public async Task<(ProductDto? Product, string[] Errors)> UpdateAsync(int id, UpdateProductDto dto)
    {
        var entity = await uow.Products.GetByIdAsync(id);
        if (entity is null) return (null, ["Product not found."]);

        if (await uow.Products.ExistsBySkuAsync(dto.SKU, excludeId: id))
            return (null, [$"Another product already uses SKU '{dto.SKU}'."]);

        entity.Name = dto.Name.Trim();
        entity.Description = dto.Description?.Trim();
        entity.SKU = dto.SKU.Trim().ToUpper();
        entity.Price = dto.Price;
        entity.CostPrice = dto.CostPrice;
        entity.ReorderLevel = dto.ReorderLevel;
        entity.ImageUrl = dto.ImageUrl?.Trim();
        entity.CategoryId = dto.CategoryId;
        entity.IsActive = dto.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await uow.Products.UpdateAsync(entity);
        await uow.SaveChangesAsync();
        cache.InvalidateDashboard();
        return (ToDto(entity), []);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await uow.Products.GetByIdAsync(id);
        if (entity is null) return false;
        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        await uow.Products.UpdateAsync(entity);
        await uow.SaveChangesAsync();
        cache.InvalidateDashboard();
        return true;
    }
}
