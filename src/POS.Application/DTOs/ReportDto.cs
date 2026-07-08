namespace POS.Application.DTOs;

public record SalesReportDto(
    DateTime From, DateTime To,
    decimal TotalRevenue, decimal TotalProfit, int TotalTransactions,
    List<SalesSummaryByDayDto> DailySummary,
    List<TopProductDto> TopProducts,
    List<PaymentMethodSummaryDto> PaymentMethods);

public record SalesSummaryByDayDto(DateTime Date, int Transactions, decimal Revenue, decimal Profit);
public record PaymentMethodSummaryDto(string Method, int Count, decimal Amount);

public record InventoryReportDto(
    int TotalProducts, int LowStockCount, int OutOfStockCount,
    decimal TotalInventoryValue, List<ProductStockDto> Products);

public record ProductStockDto(
    int ProductId, string Name, string SKU, string CategoryName,
    int CurrentStock, int ReorderLevel, decimal CostPrice, decimal StockValue, string StockStatus);
