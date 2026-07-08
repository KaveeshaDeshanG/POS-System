using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.DTOs;
using POS.Application.Interfaces;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InventoryController(IInventoryService service) : ControllerBase
{
    [HttpGet("movements")]
    public async Task<IActionResult> GetMovements([FromQuery] int? productId, [FromQuery] int pageSize = 50)
        => Ok(await service.GetMovementsAsync(productId, pageSize));

    [HttpPost("adjust")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Adjust(StockAdjustmentDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value!;
        try
        {
            await service.AdjustStockAsync(dto, userId);
            return Ok(new { message = "Stock adjusted successfully" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
