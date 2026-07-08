namespace POS.Application.DTOs;

public record DashboardDto(
    decimal TodaySales, int TodayTransactions,
    decimal MonthSales, int MonthTransactions,
    decimal TotalRevenue, int TotalProducts,
    int LowStockProducts, int TotalCustomers,
    List<TopProductDto> TopProducts,
    List<RecentSaleDto> RecentSales,
    List<SalesChartDto> WeeklySales);

public record TopProductDto(int ProductId, string ProductName, int TotalSold, decimal Revenue);
public record RecentSaleDto(string InvoiceNumber, string? CustomerName, decimal Total, DateTime SaleDate, string PaymentMethod);
public record SalesChartDto(string Label, decimal Amount, int Count);
