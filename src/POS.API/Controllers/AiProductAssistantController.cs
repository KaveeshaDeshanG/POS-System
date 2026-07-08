using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.DTOs;
using POS.Application.Interfaces;

namespace POS.API.Controllers;

// Admin-only end to end: non-admin authenticated users get 403 Forbidden here
// (the class-level role check), unauthenticated requests get 401 automatically.
[ApiController]
[Route("api/ai-product-assistant")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public class AiProductAssistantController(IAiProductAssistantService assistantService) : ControllerBase
{
    private const int MaxProductsPerConfirm = 500;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private string? UserEmail => User.FindFirstValue(ClaimTypes.Email);

    // ── POST /api/ai-product-assistant/analyze ─────────────────────────────
    [HttpPost("analyze")]
    public async Task<IActionResult> Analyze([FromBody] AiPromptAnalysisRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Prompt) || request.Prompt.Length > 500)
            return BadRequest(new { message = "Prompt is required and must be 500 characters or fewer." });

        return Ok(await assistantService.AnalyzePromptAsync(request.Prompt));
    }

    // ── POST /api/ai-product-assistant/confirm ──────────────────────────────
    [HttpPost("confirm")]
    public async Task<IActionResult> Confirm([FromBody] AiConfirmGenerationRequestDto request)
    {
        if (request.Products is null || request.Products.Count == 0)
            return BadRequest(new { message = "No products to save." });
        if (request.Products.Count > MaxProductsPerConfirm)
            return BadRequest(new { message = $"Cannot save more than {MaxProductsPerConfirm} products in a single request." });

        return Ok(await assistantService.ConfirmAndSaveAsync(UserId, UserEmail, request));
    }
}
