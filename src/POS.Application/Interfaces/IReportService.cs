using POS.Application.DTOs;

namespace POS.Application.Interfaces;

public interface IReportService
{
    Task<DashboardDto> GetDashboardAsync();
    Task<SalesReportDto> GetSalesReportAsync(DateTime from, DateTime to);
    Task<InventoryReportDto> GetInventoryReportAsync();
}
