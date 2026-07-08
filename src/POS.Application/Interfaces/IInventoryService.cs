using POS.Application.DTOs;

namespace POS.Application.Interfaces;

public interface IInventoryService
{
    Task<IEnumerable<StockMovementDto>> GetMovementsAsync(int? productId = null, int pageSize = 50);
    Task AdjustStockAsync(StockAdjustmentDto dto, string userId);
}
