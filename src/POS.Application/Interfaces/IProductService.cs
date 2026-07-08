using POS.Application.DTOs;

namespace POS.Application.Interfaces;

public interface IProductService
{
    // Paginated (primary method — all filtering/sorting/paging server-side)
    Task<PagedProductsDto> GetPagedAsync(ProductPageRequestDto request);

    // Simple lookups (used by POS terminal, dropdowns)
    Task<ProductDto?> GetByIdAsync(int id);
    Task<IEnumerable<ProductDto>> SearchAsync(string query);
    Task<IEnumerable<ProductDto>> GetLowStockAsync();
    Task<IEnumerable<ProductDto>> GetByCategoryAsync(int categoryId);
    Task<IEnumerable<ProductDto>> GetAllAsync(bool includeInactive = false);

    // Mutations
    Task<(ProductDto? Product, string[] Errors)> CreateAsync(CreateProductDto dto);
    Task<(ProductDto? Product, string[] Errors)> UpdateAsync(int id, UpdateProductDto dto);
    Task<bool> DeleteAsync(int id);
}
