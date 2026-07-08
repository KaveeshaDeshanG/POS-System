using System.Net.Http.Headers;
using System.Net.Http.Json;
using POS.Application.DTOs;
using POS.Domain.Enums;

namespace POS.Web.Services;

public class PosApiService
{
    private readonly HttpClient _http;
    private string? _accessToken;

    public PosApiService(HttpClient http) => _http = http;

    public void SetTokens(string accessToken)
    {
        _accessToken = accessToken;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }

    public void ClearTokens()
    {
        _accessToken = null;
        _http.DefaultRequestHeaders.Authorization = null;
    }

    public bool IsAuthenticated => !string.IsNullOrEmpty(_accessToken);

    // ── Auth ─────────────────────────────────────────────────────────────
    public async Task<(AuthResponseDto? Data, string? Error)> LoginAsync(LoginDto dto)
    {
        var res = await _http.PostAsJsonAsync("api/auth/login", dto);
        if (res.IsSuccessStatusCode)
            return (await res.Content.ReadFromJsonAsync<AuthResponseDto>(), null);
        var problem = await res.Content.ReadFromJsonAsync<ProblemResponse>();
        return (null, problem?.Detail ?? "Login failed.");
    }

    public async Task<(TokenResponseDto? Data, string? Error)> RefreshAsync(RefreshTokenRequestDto dto)
    {
        var res = await _http.PostAsJsonAsync("api/auth/refresh", dto);
        if (res.IsSuccessStatusCode)
            return (await res.Content.ReadFromJsonAsync<TokenResponseDto>(), null);
        var problem = await res.Content.ReadFromJsonAsync<ProblemResponse>();
        return (null, problem?.Detail ?? "Token refresh failed.");
    }

    public Task<HttpResponseMessage> LogoutAsync()
        => _http.PostAsync("api/auth/logout", null);

    public Task<ProfileDto?> GetProfileAsync()
        => _http.GetFromJsonAsync<ProfileDto>("api/auth/me");

    public Task<HttpResponseMessage> UpdateProfileAsync(UpdateProfileDto dto)
        => _http.PutAsJsonAsync("api/auth/profile", dto);

    public Task<HttpResponseMessage> ChangePasswordAsync(ChangePasswordDto dto)
        => _http.PostAsJsonAsync("api/auth/change-password", dto);

    // ── User Management ──────────────────────────────────────────────────
    public Task<List<UserSummaryDto>?> GetUsersAsync()
        => _http.GetFromJsonAsync<List<UserSummaryDto>>("api/users");

    public Task<UserDto?> GetUserAsync(string id)
        => _http.GetFromJsonAsync<UserDto>($"api/users/{id}");

    public Task<HttpResponseMessage> CreateUserAsync(CreateUserDto dto)
        => _http.PostAsJsonAsync("api/users", dto);

    public Task<HttpResponseMessage> UpdateUserAsync(string id, UpdateUserDto dto)
        => _http.PutAsJsonAsync($"api/users/{id}", dto);

    public Task<HttpResponseMessage> ChangeUserRoleAsync(string id, ChangeUserRoleDto dto)
        => _http.PutAsJsonAsync($"api/users/{id}/role", dto);

    public Task<HttpResponseMessage> ResetUserPasswordAsync(string id, AdminResetPasswordDto dto)
        => _http.PostAsJsonAsync($"api/users/{id}/reset-password", dto);

    public Task<HttpResponseMessage> ToggleUserActiveAsync(string id)
        => _http.PostAsync($"api/users/{id}/toggle-active", null);

    // ── Categories ───────────────────────────────────────────────────────
    public Task<List<CategoryDto>?> GetCategoriesAsync(bool includeInactive = false)
        => _http.GetFromJsonAsync<List<CategoryDto>>($"api/categories?includeInactive={includeInactive}");

    public Task<List<CategorySummaryDto>?> GetCategorySummariesAsync()
        => _http.GetFromJsonAsync<List<CategorySummaryDto>>("api/categories/summaries");
    public Task<HttpResponseMessage> CreateCategoryAsync(CreateCategoryDto dto)
        => _http.PostAsJsonAsync("api/categories", dto);
    public Task<HttpResponseMessage> UpdateCategoryAsync(int id, UpdateCategoryDto dto)
        => _http.PutAsJsonAsync($"api/categories/{id}", dto);
    public Task<HttpResponseMessage> DeleteCategoryAsync(int id)
        => _http.DeleteAsync($"api/categories/{id}");

    // ── Products ──────────────────────────────────────────────────────────────
    // Flat list — used by POS terminal, inventory dropdowns (loads up to 1000)
    public async Task<List<ProductDto>?> GetProductsAsync(bool includeInactive = false)
    {
        var paged = await GetProductsPagedAsync(includeInactive: includeInactive, pageSize: 1000);
        return paged?.Items.ToList();
    }

    public Task<PagedProductsDto?> GetProductsPagedAsync(
        string? search = null, int? categoryId = null,
        bool includeInactive = false, string stockFilter = "All",
        string sortBy = "Name", bool sortDescending = false,
        int page = 1, int pageSize = 10)
    {
        var qs = new List<string>
        {
            $"page={page}", $"pageSize={pageSize}",
            $"sortBy={sortBy}", $"sortDir={( sortDescending ? "desc" : "asc" )}",
            $"stockFilter={stockFilter}",
            $"includeInactive={includeInactive}"
        };
        if (!string.IsNullOrEmpty(search))  qs.Add($"search={Uri.EscapeDataString(search)}");
        if (categoryId.HasValue)            qs.Add($"categoryId={categoryId}");
        return _http.GetFromJsonAsync<PagedProductsDto>($"api/products?{string.Join("&", qs)}");
    }

    public Task<List<ProductDto>?> SearchProductsAsync(string q)
        => _http.GetFromJsonAsync<List<ProductDto>>($"api/products/search?q={Uri.EscapeDataString(q)}");
    public Task<List<ProductDto>?> GetLowStockProductsAsync()
        => _http.GetFromJsonAsync<List<ProductDto>>("api/products/low-stock");
    public Task<List<ProductDto>?> GetProductsByCategoryAsync(int categoryId)
        => _http.GetFromJsonAsync<List<ProductDto>>($"api/products/category/{categoryId}");
    public Task<HttpResponseMessage> CreateProductAsync(CreateProductDto dto)
        => _http.PostAsJsonAsync("api/products", dto);
    public Task<HttpResponseMessage> UpdateProductAsync(int id, UpdateProductDto dto)
        => _http.PutAsJsonAsync($"api/products/{id}", dto);
    public Task<HttpResponseMessage> DeleteProductAsync(int id)
        => _http.DeleteAsync($"api/products/{id}");

    public async Task<(BulkImportResultDto? Result, string? Error)> BulkImportProductsFileAsync(
        Stream fileStream, string fileName)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StreamContent(fileStream), "file", fileName);
        var res = await _http.PostAsync("api/products/bulk/import", content);
        if (res.IsSuccessStatusCode)
            return (await res.Content.ReadFromJsonAsync<BulkImportResultDto>(), null);
        var problem = await res.Content.ReadFromJsonAsync<MessageResponse>();
        return (null, problem?.Message ?? "Import failed.");
    }

    public string GetBulkImportTemplateUrl() => $"{_http.BaseAddress}api/products/bulk/template";

    public async Task<(ProductSeedResultDto? Result, string? Error)> SeedSampleProductsAsync(
        int minPerCategory = 20, int maxPerCategory = 50)
    {
        var res = await _http.PostAsync(
            $"api/products/seed-sample-data?minPerCategory={minPerCategory}&maxPerCategory={maxPerCategory}", null);
        if (res.IsSuccessStatusCode)
            return (await res.Content.ReadFromJsonAsync<ProductSeedResultDto>(), null);
        var problem = await res.Content.ReadFromJsonAsync<MessageResponse>();
        return (null, problem?.Message ?? "Sample data generation failed.");
    }

    // ── Customers ────────────────────────────────────────────────────────
    public Task<List<CustomerDto>?> GetCustomersAsync()
        => _http.GetFromJsonAsync<List<CustomerDto>>("api/customers");
    public Task<List<CustomerDto>?> SearchCustomersAsync(string q)
        => _http.GetFromJsonAsync<List<CustomerDto>>($"api/customers/search?q={Uri.EscapeDataString(q)}");
    public Task<HttpResponseMessage> CreateCustomerAsync(CreateCustomerDto dto)
        => _http.PostAsJsonAsync("api/customers", dto);
    public Task<HttpResponseMessage> UpdateCustomerAsync(int id, UpdateCustomerDto dto)
        => _http.PutAsJsonAsync($"api/customers/{id}", dto);

    // ── Sales ────────────────────────────────────────────────────────────
    public Task<PagedSalesDto?> GetSalesPagedAsync(
        DateTime? from = null, DateTime? to = null,
        string? search = null, SaleStatus? status = null,
        PaymentMethod? paymentMethod = null,
        int page = 1, int pageSize = 25)
    {
        var qs = new List<string> { $"page={page}", $"pageSize={pageSize}" };
        if (from.HasValue)          qs.Add($"from={from:yyyy-MM-dd}");
        if (to.HasValue)            qs.Add($"to={to:yyyy-MM-dd}");
        if (!string.IsNullOrEmpty(search)) qs.Add($"search={Uri.EscapeDataString(search)}");
        if (status.HasValue)        qs.Add($"status={status}");
        if (paymentMethod.HasValue) qs.Add($"paymentMethod={paymentMethod}");
        return _http.GetFromJsonAsync<PagedSalesDto>($"api/sales?{string.Join("&", qs)}");
    }

    public Task<SaleTodayStatsDto?> GetTodayStatsAsync()
        => _http.GetFromJsonAsync<SaleTodayStatsDto>("api/sales/stats/today");

    public Task<SaleDto?> GetSaleAsync(int id) => _http.GetFromJsonAsync<SaleDto>($"api/sales/{id}");
    public Task<HttpResponseMessage> CreateSaleAsync(CreateSaleDto dto) => _http.PostAsJsonAsync("api/sales", dto);
    public Task<HttpResponseMessage> CancelSaleAsync(int id) => _http.PostAsync($"api/sales/{id}/cancel", null);
    public string GetInvoicePdfUrl(int id) => $"{_http.BaseAddress}api/sales/{id}/invoice/pdf";

    // ── Inventory ────────────────────────────────────────────────────────
    public Task<List<StockMovementDto>?> GetStockMovementsAsync(int? productId = null)
        => _http.GetFromJsonAsync<List<StockMovementDto>>($"api/inventory/movements{(productId.HasValue ? "?productId=" + productId : "")}");
    public Task<HttpResponseMessage> AdjustStockAsync(StockAdjustmentDto dto)
        => _http.PostAsJsonAsync("api/inventory/adjust", dto);

    // ── Reports ──────────────────────────────────────────────────────────
    public Task<DashboardDto?> GetDashboardAsync() => _http.GetFromJsonAsync<DashboardDto>("api/reports/dashboard");
    public Task<SalesReportDto?> GetSalesReportAsync(DateTime from, DateTime to)
        => _http.GetFromJsonAsync<SalesReportDto>($"api/reports/sales?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
    public Task<InventoryReportDto?> GetInventoryReportAsync()
        => _http.GetFromJsonAsync<InventoryReportDto>("api/reports/inventory");

    // ── AI Product Assistant (Admin only) ───────────────────────────────
    public async Task<(AiPromptAnalysisResultDto? Result, string? Error)> AnalyzeAiPromptAsync(string prompt)
    {
        var res = await _http.PostAsJsonAsync("api/ai-product-assistant/analyze", new AiPromptAnalysisRequestDto(prompt));
        if (res.IsSuccessStatusCode)
            return (await res.Content.ReadFromJsonAsync<AiPromptAnalysisResultDto>(), null);
        var problem = await res.Content.ReadFromJsonAsync<MessageResponse>();
        return (null, problem?.Message ?? "Analysis failed.");
    }

    public async Task<(AiGenerationSaveResultDto? Result, string? Error)> ConfirmAiGenerationAsync(
        AiConfirmGenerationRequestDto request)
    {
        var res = await _http.PostAsJsonAsync("api/ai-product-assistant/confirm", request);
        if (res.IsSuccessStatusCode)
            return (await res.Content.ReadFromJsonAsync<AiGenerationSaveResultDto>(), null);
        var problem = await res.Content.ReadFromJsonAsync<MessageResponse>();
        return (null, problem?.Message ?? "Save failed.");
    }

    // ── Internal ─────────────────────────────────────────────────────────
    private record ProblemResponse(string? Title, string? Detail, int? Status);
    private record MessageResponse(string? Message);
}
