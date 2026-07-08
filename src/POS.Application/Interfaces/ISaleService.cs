using POS.Application.DTOs;
using POS.Domain.Enums;

namespace POS.Application.Interfaces;

public interface ISaleService
{
    // Paginated history
    Task<PagedSalesDto> GetPagedAsync(
        DateTime? from = null, DateTime? to = null,
        string? invoiceSearch = null, SaleStatus? status = null,
        PaymentMethod? paymentMethod = null,
        int page = 1, int pageSize = 25);

    // Lookups
    Task<SaleDto?> GetByIdAsync(int id);
    Task<SaleDto?> GetByInvoiceNumberAsync(string invoiceNumber);

    // Pre-sale validation (called from terminal before processing)
    Task<SaleValidationResult> ValidateCartAsync(CreateSaleDto dto);

    // Mutations
    Task<(SaleDto? Sale, string[] Errors)> CreateAsync(CreateSaleDto dto, string cashierId, string cashierName);
    Task<(bool Success, string[] Errors)>  CancelAsync(int id);

    // Stats
    Task<SaleTodayStatsDto> GetTodayStatsAsync();
    Task<string>            GenerateInvoiceNumberAsync();
}
