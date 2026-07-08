using Microsoft.Extensions.Caching.Memory;
using POS.Application.Common;
using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Domain.Entities;
using POS.Domain.Interfaces;

namespace POS.Application.Services;

public class InventoryService(IUnitOfWork uow, IMemoryCache cache) : IInventoryService
{
    public async Task<IEnumerable<StockMovementDto>> GetMovementsAsync(int? productId = null, int pageSize = 50)
    {
        var all = productId.HasValue
            ? await uow.StockMovements.FindAsync(m => m.ProductId == productId.Value)
            : await uow.StockMovements.GetAllAsync();
        return all.OrderByDescending(m => m.CreatedAt).Take(pageSize)
            .Select(m => new StockMovementDto(m.Id, m.ProductId, m.Product?.Name ?? "",
                m.MovementType.ToString(), m.Quantity, m.PreviousStock, m.NewStock, m.Reference, m.CreatedAt));
    }

    public async Task AdjustStockAsync(StockAdjustmentDto dto, string userId)
    {
        var product = await uow.Products.GetByIdAsync(dto.ProductId)
            ?? throw new InvalidOperationException("Product not found");
        var prev = product.StockQuantity;
        product.StockQuantity += dto.Quantity;
        product.UpdatedAt = DateTime.UtcNow;
        await uow.Products.UpdateAsync(product);
        await uow.StockMovements.AddAsync(new StockMovement
        {
            ProductId = dto.ProductId, MovementType = dto.MovementType,
            Quantity = dto.Quantity, PreviousStock = prev,
            NewStock = product.StockQuantity, Reference = dto.Reference,
            Notes = dto.Notes, UserId = userId
        });
        await uow.SaveChangesAsync();
        cache.InvalidateDashboard();
    }
}
