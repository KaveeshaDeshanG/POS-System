using POS.Domain.Enums;

namespace POS.Application.DTOs;

// ── Cart / create DTOs ────────────────────────────────────────────────────────
public record CartItemDto(
    int     ProductId,
    string  ProductName,
    string  SKU,
    decimal UnitPrice,
    int     Quantity,
    decimal LineDiscount,
    decimal LineTotal,
    int     AvailableStock);

public record CreateSaleItemDto(int ProductId, int Quantity, decimal LineDiscount = 0);

public record CreateSaleDto(
    int?          CustomerId,
    List<CreateSaleItemDto> Items,
    decimal       SaleDiscount,
    decimal       TaxRate,
    PaymentMethod PaymentMethod,
    string?       Notes);

// ── Response DTOs ─────────────────────────────────────────────────────────────
public record SaleItemDto(
    int     ProductId,
    string  ProductName,
    string  SKU,
    int     Quantity,
    decimal UnitPrice,
    decimal LineDiscount,
    decimal LineTotal);

public record SaleDto(
    int           Id,
    string        InvoiceNumber,
    int?          CustomerId,
    string?       CustomerName,
    string        CashierId,
    string        CashierName,
    DateTime      SaleDate,
    decimal       SubTotal,
    decimal       SaleDiscount,
    decimal       TaxRate,
    decimal       TaxAmount,
    decimal       Total,
    PaymentMethod PaymentMethod,
    SaleStatus    Status,
    string?       Notes,
    List<SaleItemDto> Items);

public record SaleSummaryDto(
    int           Id,
    string        InvoiceNumber,
    string?       CustomerName,
    string        CashierName,
    DateTime      SaleDate,
    decimal       Total,
    int           ItemCount,
    PaymentMethod PaymentMethod,
    SaleStatus    Status);

// ── Paged response ────────────────────────────────────────────────────────────
public record PagedSalesDto(
    IEnumerable<SaleSummaryDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages,
    bool HasPrevious,
    bool HasNext);

// ── Validation result ─────────────────────────────────────────────────────────
public record SaleValidationResult(bool IsValid, string[] Errors);

// ── Quick stats ───────────────────────────────────────────────────────────────
public record SaleTodayStatsDto(
    decimal TodayRevenue,
    int     TodayTransactions,
    decimal AvgTransactionValue);
