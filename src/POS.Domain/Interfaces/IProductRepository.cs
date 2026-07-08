using POS.Domain.Common;
using POS.Domain.Entities;

namespace POS.Domain.Interfaces;

public interface IProductRepository : IRepository<Product>
{
    Task<PagedResult<Product>> GetPagedAsync(ProductQuery query, CancellationToken ct = default);
    Task<Product?> GetBySkuAsync(string sku);
    Task<bool> ExistsBySkuAsync(string sku, int? excludeId = null);
    Task<HashSet<string>> GetExistingSkusAsync(IEnumerable<string> skus);
    Task<IEnumerable<Product>> GetLowStockAsync();
    Task<IEnumerable<Product>> GetByCategoryAsync(int categoryId);
    IQueryable<Product> GetQueryable();
}
