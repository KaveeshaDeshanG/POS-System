using Microsoft.Extensions.Caching.Memory;
using POS.Application.Common;
using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Domain.Enums;
using POS.Domain.Interfaces;

namespace POS.Application.Services;

public class ReportService(IUnitOfWork uow, IMemoryCache cache) : IReportService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    public async Task<DashboardDto> GetDashboardAsync()
    {
        const string key = CacheKeys.Dashboard;
        if (cache.TryGetValue(key, out DashboardDto? cached) && cached is not null)
            return cached;

        var today      = DateTime.UtcNow.Date;
        var tomorrow   = today.AddDays(1);
        var monthStart = new DateTime(today.Year, today.Month, 1);

        // ── SQL-level aggregates via ISaleRepository ───────────────────────────
        var todayRevenue = await uow.Sales.GetTotalRevenueAsync(today, tomorrow);
        var todayCount   = await uow.Sales.GetTransactionCountAsync(today, tomorrow);
        var monthRevenue = await uow.Sales.GetTotalRevenueAsync(monthStart, tomorrow);
        var monthCount   = await uow.Sales.GetTransactionCountAsync(monthStart, tomorrow);
        var totalRevenue = await uow.Sales.GetTotalRevenueAsync();

        // ── Product stats — use count queries, not full load ───────────────────
        var totalProducts    = await uow.Products.CountAsync(p => p.IsActive);
        var lowStockProducts = await uow.Products.CountAsync(p => p.IsActive && p.StockQuantity <= p.ReorderLevel);
        var totalCustomers   = await uow.Customers.CountAsync(c => c.IsActive);

        // ── Top products (paginated query for top 5 by revenue) ────────────────
        var topProductQuery = new Domain.Common.ProductQuery(PageSize: 5);
        var recentSalesPage = await uow.Sales.GetPagedAsync(
            new Domain.Common.SaleQuery(today, tomorrow, PageSize: 5));

        // Load last 30 days for charts/top products (scoped, not all-time)
        var thirtyDaysAgo = today.AddDays(-30);
        var salesPage = await uow.Sales.GetPagedAsync(
            new Domain.Common.SaleQuery(thirtyDaysAgo, tomorrow, PageSize: 1000));
        var recentSalesList = salesPage.Items.ToList();

        var topProducts = recentSalesList
            .SelectMany(s => s.Items, (_, i) => i)
            .GroupBy(i => new { i.ProductId, i.ProductName })
            .Select(g => new TopProductDto(g.Key.ProductId, g.Key.ProductName,
                g.Sum(i => i.Quantity), g.Sum(i => i.Total)))
            .OrderByDescending(p => p.TotalSold)
            .Take(5)
            .ToList();

        var recentSales = recentSalesPage.Items
            .Select(s => new RecentSaleDto(s.InvoiceNumber, s.Customer?.Name,
                s.Total, s.SaleDate, s.PaymentMethod.ToString()))
            .ToList();

        // ── Weekly bar chart (last 7 days) ────────────────────────────────────
        var weeklySales = Enumerable.Range(0, 7).Select(i =>
        {
            var day      = today.AddDays(-i);
            var daySales = recentSalesList
                .Where(s => s.SaleDate.Date == day && s.Status == SaleStatus.Completed)
                .ToList();
            return new SalesChartDto(day.ToString("ddd"), daySales.Sum(s => s.Total), daySales.Count);
        }).Reverse().ToList();

        var result = new DashboardDto(
            todayRevenue, todayCount,
            monthRevenue, monthCount,
            totalRevenue,
            totalProducts, lowStockProducts, totalCustomers,
            topProducts, recentSales, weeklySales);

        cache.Set(key, result, CacheTtl);
        return result;
    }

    public async Task<SalesReportDto> GetSalesReportAsync(DateTime from, DateTime to)
    {
        var cacheKey = $"sales-report:{from:yyyyMMdd}:{to:yyyyMMdd}";
        if (cache.TryGetValue(cacheKey, out SalesReportDto? cached) && cached is not null)
            return cached;

        // Load only the date range needed
        var salesPage = await uow.Sales.GetPagedAsync(
            new Domain.Common.SaleQuery(from, to, Status: SaleStatus.Completed, PageSize: 10000));
        var sales = salesPage.Items.ToList();

        // Build product cost lookup (load only products referenced in these sales)
        var productIds   = sales.SelectMany(s => s.Items).Select(i => i.ProductId).Distinct().ToHashSet();
        var allProducts  = await uow.Products.FindAsync(p => productIds.Contains(p.Id));
        var costByProduct = allProducts.ToDictionary(p => p.Id, p => p.CostPrice);

        var daily = sales
            .GroupBy(s => s.SaleDate.Date)
            .Select(g =>
            {
                var revenue = g.Sum(s => s.Total);
                var profit  = g.SelectMany(s => s.Items)
                               .Sum(i => (i.UnitPrice - costByProduct.GetValueOrDefault(i.ProductId)) * i.Quantity);
                return new SalesSummaryByDayDto(g.Key, g.Count(), revenue, profit);
            })
            .OrderBy(d => d.Date)
            .ToList();

        var topProducts = sales
            .SelectMany(s => s.Items)
            .GroupBy(i => new { i.ProductId, i.ProductName })
            .Select(g => new TopProductDto(g.Key.ProductId, g.Key.ProductName,
                g.Sum(i => i.Quantity), g.Sum(i => i.Total)))
            .OrderByDescending(p => p.Revenue)
            .Take(10)
            .ToList();

        var paymentMethods = sales
            .GroupBy(s => s.PaymentMethod)
            .Select(g => new PaymentMethodSummaryDto(g.Key.ToString(), g.Count(), g.Sum(s => s.Total)))
            .ToList();

        var totalProfit = sales
            .SelectMany(s => s.Items)
            .Sum(i => (i.UnitPrice - costByProduct.GetValueOrDefault(i.ProductId)) * i.Quantity);

        var result = new SalesReportDto(from, to, sales.Sum(s => s.Total),
            totalProfit, sales.Count, daily, topProducts, paymentMethods);

        cache.Set(cacheKey, result, CacheTtl);
        return result;
    }

    public async Task<InventoryReportDto> GetInventoryReportAsync()
    {
        const string key = CacheKeys.InventoryReport;
        if (cache.TryGetValue(key, out InventoryReportDto? cached) && cached is not null)
            return cached;

        var paged = await uow.Products.GetPagedAsync(
            new Domain.Common.ProductQuery(IncludeInactive: false, PageSize: 10000));
        var products = paged.Items.ToList();

        var productItems = products.Select(p =>
        {
            var status = p.StockQuantity == 0 ? "Out of Stock"
                : p.StockQuantity <= p.ReorderLevel ? "Low Stock"
                : "In Stock";
            return new ProductStockDto(
                p.Id, p.Name, p.SKU, p.Category?.Name ?? string.Empty,
                p.StockQuantity, p.ReorderLevel, p.CostPrice,
                p.StockQuantity * p.CostPrice, status);
        }).OrderBy(p => p.StockStatus).ToList();

        var result = new InventoryReportDto(
            products.Count,
            products.Count(p => p.StockQuantity > 0 && p.StockQuantity <= p.ReorderLevel),
            products.Count(p => p.StockQuantity == 0),
            products.Sum(p => p.StockQuantity * p.CostPrice),
            productItems);

        cache.Set(key, result, CacheTtl);
        return result;
    }
}
