using Microsoft.Extensions.Caching.Memory;

namespace POS.Application.Common;

public static class CacheKeys
{
    public const string Dashboard = "dashboard";
    public const string InventoryReport = "inventory-report";
}

// Any mutation that changes product counts, stock levels, or stock value must
// call this so ReportService's cached "dashboard"/"inventory-report" entries
// (5-minute TTL) don't serve stale numbers until they expire on their own.
public static class CacheInvalidationExtensions
{
    public static void InvalidateDashboard(this IMemoryCache cache)
    {
        cache.Remove(CacheKeys.Dashboard);
        cache.Remove(CacheKeys.InventoryReport);
    }
}
