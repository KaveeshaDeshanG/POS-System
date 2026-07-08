namespace POS.Domain.Common;

public enum ProductSortBy { Name, SKU, Price, CostPrice, Stock, Category, CreatedAt }
public enum StockFilter   { All, InStock, LowStock, OutOfStock }

public record ProductQuery(
    string?       Search         = null,
    int?          CategoryId     = null,
    bool          IncludeInactive = false,
    StockFilter   StockFilter    = StockFilter.All,
    ProductSortBy SortBy         = ProductSortBy.Name,
    bool          SortDescending = false,
    int           Page           = 1,
    int           PageSize       = 10);