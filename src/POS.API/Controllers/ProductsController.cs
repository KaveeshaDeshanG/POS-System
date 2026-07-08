using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.DTOs;
using POS.Application.Interfaces;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class ProductsController(
    IProductService service, IBulkImportService bulkImportService, IProductSeederService seederService)
    : ControllerBase
{
    private const int MaxBulkItems = 5000;
    private static readonly string[] SupportedImportExtensions = [".csv", ".xlsx", ".xls"];
    // ── GET /api/products ─────────────────────────────────────────────────
    // Query params: page, pageSize, search, categoryId, sortBy, sortDir,
    //               includeInactive, stockFilter (All|InStock|LowStock|OutOfStock)
    [HttpGet]
    public async Task<IActionResult> GetPaged(
        [FromQuery] string?  search          = null,
        [FromQuery] int?     categoryId      = null,
        [FromQuery] bool     includeInactive = false,
        [FromQuery] string   stockFilter     = "All",
        [FromQuery] string   sortBy          = "Name",
        [FromQuery] string   sortDir         = "asc",
        [FromQuery] int      page            = 1,
        [FromQuery] int      pageSize        = 10)
    {
        var req = new ProductPageRequestDto(
            search, categoryId, includeInactive,
            stockFilter, sortBy, sortDir == "desc",
            page, pageSize);

        var result = await service.GetPagedAsync(req);

        Response.Headers.Append("X-Total-Count",  result.TotalCount.ToString());
        Response.Headers.Append("X-Total-Pages",  result.TotalPages.ToString());
        Response.Headers.Append("X-Current-Page", result.Page.ToString());
        Response.Headers.Append("Access-Control-Expose-Headers",
            "X-Total-Count, X-Total-Pages, X-Current-Page");

        return Ok(result);
    }

    // ── GET /api/products/{id} ────────────────────────────────────────────
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await service.GetByIdAsync(id);
        return result is null ? NotFound() : Ok(result);
    }

    // ── GET /api/products/search?q= ───────────────────────────────────────
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest(new { message = "Search query cannot be empty." });
        return Ok(await service.SearchAsync(q));
    }

    // ── GET /api/products/low-stock ───────────────────────────────────────
    [HttpGet("low-stock")]
    public async Task<IActionResult> LowStock()
        => Ok(await service.GetLowStockAsync());

    // ── GET /api/products/category/{id} ──────────────────────────────────
    [HttpGet("category/{categoryId:int}")]
    public async Task<IActionResult> ByCategory(int categoryId)
        => Ok(await service.GetByCategoryAsync(categoryId));

    // ── POST /api/products ────────────────────────────────────────────────
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto)
    {
        var (product, errors) = await service.CreateAsync(dto);
        if (product is null)
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["product"] = errors }));
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    // ── PUT /api/products/{id} ────────────────────────────────────────────
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
    {
        var (product, errors) = await service.UpdateAsync(id, dto);
        if (product is null && errors.Length > 0)
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["product"] = errors }));
        return product is null ? NotFound() : Ok(product);
    }

    // ── DELETE /api/products/{id} ─────────────────────────────────────────
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await service.DeleteAsync(id);
        return result ? NoContent() : NotFound();
    }

    // ── POST /api/products/bulk — JSON array of products ──────────────────
    [HttpPost("bulk")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> BulkCreate([FromBody] List<CreateProductDto> products)
    {
        if (products is null || products.Count == 0)
            return BadRequest(new { message = "No products supplied." });
        if (products.Count > MaxBulkItems)
            return BadRequest(new { message = $"Cannot import more than {MaxBulkItems} products in a single request." });

        var rows = products.Select((p, i) => new BulkProductRowDto(
            i + 1, p.Name, p.Description, p.SKU, p.Price, p.CostPrice,
            p.StockQuantity, p.ReorderLevel, p.ImageUrl, p.CategoryId, null)).ToList();

        return Ok(await bulkImportService.ImportAsync(rows));
    }

    // ── POST /api/products/bulk/import — CSV or Excel file upload ─────────
    [HttpPost("bulk/import")]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(20_000_000)]
    public async Task<IActionResult> BulkImportFile(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "No file uploaded." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!SupportedImportExtensions.Contains(ext))
            return BadRequest(new { message = "Unsupported file type. Upload a .csv, .xlsx, or .xls file." });

        using var stream = file.OpenReadStream();
        var result = ext == ".csv"
            ? await bulkImportService.ImportFromCsvAsync(stream)
            : await bulkImportService.ImportFromExcelAsync(stream);

        return Ok(result);
    }

    // ── POST /api/products/seed-sample-data — generate realistic test data ─
    [HttpPost("seed-sample-data")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SeedSampleData(
        [FromQuery] int minPerCategory = 20, [FromQuery] int maxPerCategory = 50)
    {
        if (minPerCategory < 1 || maxPerCategory < minPerCategory || maxPerCategory > 200)
            return BadRequest(new { message = "minPerCategory must be >= 1 and maxPerCategory must be >= minPerCategory (max 200)." });

        return Ok(await seederService.SeedSampleDataAsync(minPerCategory, maxPerCategory));
    }

    // ── GET /api/products/bulk/template — starter CSV for imports ─────────
    [HttpGet("bulk/template")]
    public IActionResult BulkImportTemplate()
    {
        const string csv =
            "Name,Description,SKU,Price,CostPrice,StockQuantity,ReorderLevel,ImageUrl,Category\n" +
            "Wireless Mouse,Ergonomic 2.4GHz mouse,WM-001,19.99,9.50,100,10,,Accessories\n";
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "product-import-template.csv");
    }
}
