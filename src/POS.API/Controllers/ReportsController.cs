using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Interfaces;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController(IReportService service) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard() => Ok(await service.GetDashboardAsync());

    [HttpGet("sales")]
    public async Task<IActionResult> SalesReport([FromQuery] DateTime from, [FromQuery] DateTime to)
        => Ok(await service.GetSalesReportAsync(from, to));

    [HttpGet("inventory")]
    public async Task<IActionResult> InventoryReport()
        => Ok(await service.GetInventoryReportAsync());
}
