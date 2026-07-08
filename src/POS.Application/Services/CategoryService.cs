using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Domain.Entities;
using POS.Domain.Interfaces;

namespace POS.Application.Services;

public class CategoryService(IUnitOfWork uow) : ICategoryService
{
    // ── Mapping ───────────────────────────────────────────────────────────────
    private static string ToSlug(string name) =>
        name.Trim().ToLower()
            .Replace(" ", "-")
            .Replace("&", "and")
            .Replace("/", "-");

    private async Task<CategoryDto> ToDtoAsync(Category c)
    {
        var active = await uow.Products.CountAsync(p => p.CategoryId == c.Id && p.IsActive);
        var total  = await uow.Products.CountAsync(p => p.CategoryId == c.Id);
        return new CategoryDto(c.Id, c.Name, c.Description, ToSlug(c.Name),
            c.IsActive, active, total, c.CreatedAt, c.UpdatedAt);
    }

    // ── Queries ───────────────────────────────────────────────────────────────
    public async Task<IEnumerable<CategoryDto>> GetAllAsync(bool includeInactive = false)
    {
        var cats = await uow.Categories.GetAllAsync();
        if (!includeInactive) cats = cats.Where(c => c.IsActive);

        var result = new List<CategoryDto>();
        foreach (var c in cats.OrderBy(c => c.Name))
            result.Add(await ToDtoAsync(c));
        return result;
    }

    public async Task<IEnumerable<CategorySummaryDto>> GetSummariesAsync()
    {
        var cats = await uow.Categories.FindAsync(c => c.IsActive);
        var result = new List<CategorySummaryDto>();
        foreach (var c in cats.OrderBy(c => c.Name))
        {
            var count = await uow.Products.CountAsync(p => p.CategoryId == c.Id && p.IsActive);
            result.Add(new CategorySummaryDto(c.Id, c.Name, c.IsActive, count));
        }
        return result;
    }

    public async Task<CategoryDto?> GetByIdAsync(int id)
    {
        var c = await uow.Categories.GetByIdAsync(id);
        return c is null ? null : await ToDtoAsync(c);
    }

    // ── Mutations ─────────────────────────────────────────────────────────────
    public async Task<(CategoryDto? Category, string[] Errors)> CreateAsync(CreateCategoryDto dto)
    {
        var trimmed = dto.Name.Trim();

        var existing = await uow.Categories.FindAsync(c =>
            c.Name.ToLower() == trimmed.ToLower());
        if (existing.Any())
            return (null, [$"A category named '{trimmed}' already exists."]);

        var entity = new Category
        {
            Name = trimmed,
            Description = dto.Description?.Trim()
        };

        await uow.Categories.AddAsync(entity);
        await uow.SaveChangesAsync();
        return (await ToDtoAsync(entity), []);
    }

    public async Task<(CategoryDto? Category, string[] Errors)> UpdateAsync(int id, UpdateCategoryDto dto)
    {
        var entity = await uow.Categories.GetByIdAsync(id);
        if (entity is null) return (null, ["Category not found."]);

        var trimmed = dto.Name.Trim();

        var conflict = await uow.Categories.FindAsync(c =>
            c.Name.ToLower() == trimmed.ToLower() && c.Id != id);
        if (conflict.Any())
            return (null, [$"Another category named '{trimmed}' already exists."]);

        // Guard: cannot deactivate a category that has active products
        if (!dto.IsActive && entity.IsActive)
        {
            var activeCount = await uow.Products.CountAsync(p => p.CategoryId == id && p.IsActive);
            if (activeCount > 0)
                return (null, [$"Cannot deactivate '{entity.Name}' — it has {activeCount} active product(s). Deactivate or reassign those products first."]);
        }

        entity.Name        = trimmed;
        entity.Description = dto.Description?.Trim();
        entity.IsActive    = dto.IsActive;
        entity.UpdatedAt   = DateTime.UtcNow;

        await uow.Categories.UpdateAsync(entity);
        await uow.SaveChangesAsync();
        return (await ToDtoAsync(entity), []);
    }

    public async Task<(bool Success, string[] Errors)> DeleteAsync(int id)
    {
        var entity = await uow.Categories.GetByIdAsync(id);
        if (entity is null) return (false, ["Category not found."]);

        var activeProducts = await uow.Products.CountAsync(p => p.CategoryId == id && p.IsActive);
        if (activeProducts > 0)
            return (false, [$"Cannot delete '{entity.Name}' — it still has {activeProducts} active product(s). Move or deactivate them first."]);

        entity.IsActive  = false;
        entity.UpdatedAt = DateTime.UtcNow;
        await uow.Categories.UpdateAsync(entity);
        await uow.SaveChangesAsync();
        return (true, []);
    }
}
