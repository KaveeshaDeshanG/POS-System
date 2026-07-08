using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Domain.Enums;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class SalesController(ISaleService saleService, IInvoiceService invoiceService) : ControllerBase
{
    private string UserId   => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private string UserName => User.FindFirstValue("fullName") ?? User.FindFirstValue(ClaimTypes.Email) ?? "Cashier";

    // ── GET /api/sales ────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> GetPaged(
        [FromQuery] DateTime?      from          = null,
        [FromQuery] DateTime?      to            = null,
        [FromQuery] string?        search        = null,
        [FromQuery] SaleStatus?    status        = null,
        [FromQuery] PaymentMethod? paymentMethod = null,
        [FromQuery] int            page          = 1,
        [FromQuery] int            pageSize      = 25)
    {
        var result = await saleService.GetPagedAsync(from, to, search, status, paymentMethod, page, pageSize);
        Response.Headers.Append("X-Total-Count",  result.TotalCount.ToString());
        Response.Headers.Append("X-Total-Pages",  result.TotalPages.ToString());
        Response.Headers.Append("Access-Control-Expose-Headers", "X-Total-Count,X-Total-Pages");
        return Ok(result);
    }

    // ── GET /api/sales/stats/today ────────────────────────────────────────
    [HttpGet("stats/today")]
    public async Task<IActionResult> TodayStats()
        => Ok(await saleService.GetTodayStatsAsync());

    // ── GET /api/sales/{id} ───────────────────────────────────────────────
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await saleService.GetByIdAsync(id);
        return result is null ? NotFound() : Ok(result);
    }

    // ── GET /api/sales/invoice/{number} ──────────────────────────────────
    [HttpGet("invoice/{invoiceNumber}")]
    public async Task<IActionResult> GetByInvoice(string invoiceNumber)
    {
        var result = await saleService.GetByInvoiceNumberAsync(invoiceNumber);
        return result is null ? NotFound() : Ok(result);
    }

    // ── POST /api/sales/validate ──────────────────────────────────────────
    [HttpPost("validate")]
    public async Task<IActionResult> Validate([FromBody] CreateSaleDto dto)
        => Ok(await saleService.ValidateCartAsync(dto));

    // ── POST /api/sales ───────────────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSaleDto dto)
    {
        var (sale, errors) = await saleService.CreateAsync(dto, UserId, UserName);
        if (sale is null)
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["sale"] = errors }));
        return CreatedAtAction(nameof(GetById), new { id = sale.Id }, sale);
    }

    // ── POST /api/sales/{id}/cancel ───────────────────────────────────────
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Cancel(int id)
    {
        var (success, errors) = await saleService.CancelAsync(id);
        if (!success)
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["sale"] = errors }));
        return Ok(new { message = "Sale cancelled and stock restored." });
    }

    // ── GET /api/sales/{id}/invoice/pdf ───────────────────────────────────
    [HttpGet("{id:int}/invoice/pdf")]
    public async Task<IActionResult> GetInvoicePdf(int id)
    {
        var sale = await saleService.GetByIdAsync(id);
        if (sale is null) return NotFound();
        var pdf = await invoiceService.GeneratePdfAsync(sale);
        return File(pdf, "application/pdf", $"invoice-{sale.InvoiceNumber}.pdf");
    }
}
