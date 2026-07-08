using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.DTOs;
using POS.Application.Interfaces;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class CategoriesController(ICategoryService service) : ControllerBase
{
    /// <summary>List all categories with active and total product counts.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false)
        => Ok(await service.GetAllAsync(includeInactive));

    /// <summary>Lightweight list for dropdowns — active categories only.</summary>
    [HttpGet("summaries")]
    public async Task<IActionResult> GetSummaries()
        => Ok(await service.GetSummariesAsync());

    /// <summary>Get a single category by ID.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await service.GetByIdAsync(id);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Create a new category (Admin only).</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateCategoryDto dto)
    {
        var (category, errors) = await service.CreateAsync(dto);
        if (category is null)
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["category"] = errors }));
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category);
    }

    /// <summary>Update a category (Admin only).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryDto dto)
    {
        var (category, errors) = await service.UpdateAsync(id, dto);
        if (category is null && errors.Length > 0)
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["category"] = errors }));
        return category is null ? NotFound() : Ok(category);
    }

    /// <summary>Soft-delete a category (Admin only). Blocked if it has active products.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, errors) = await service.DeleteAsync(id);
        if (!success && errors.Length > 0)
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["category"] = errors }));
        return success ? NoContent() : NotFound();
    }
}
