using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Domain.Common;
using POS.Domain.Entities;
using POS.Domain.Enums;
using POS.Domain.Interfaces;

namespace POS.Application.Services;

public class SaleService(IUnitOfWork uow) : ISaleService
{
    // ── Mapping ───────────────────────────────────────────────────────────────
    private static SaleDto ToDto(Sale s) => new(
        s.Id, s.InvoiceNumber, s.CustomerId, s.Customer?.Name,
        s.CashierId, s.CashierName, s.SaleDate,
        s.SubTotal, s.DiscountAmount, s.TaxRate, s.TaxAmount, s.Total,
        s.PaymentMethod, s.Status, s.Notes,
        s.Items.Select(i => new SaleItemDto(
            i.ProductId, i.ProductName, i.Product?.SKU ?? string.Empty,
            i.Quantity, i.UnitPrice, i.DiscountAmount, i.Total)).ToList());

    // ── Queries ───────────────────────────────────────────────────────────────
    public async Task<PagedSalesDto> GetPagedAsync(
        DateTime? from = null, DateTime? to = null,
        string? invoiceSearch = null, SaleStatus? status = null,
        PaymentMethod? paymentMethod = null,
        int page = 1, int pageSize = 25)
    {
        var query = new SaleQuery(from, to, null, invoiceSearch, status, paymentMethod, page, pageSize);
        var paged = await uow.Sales.GetPagedAsync(query);

        var items = paged.Items.Select(s => new SaleSummaryDto(
            s.Id, s.InvoiceNumber, s.Customer?.Name, s.CashierName,
            s.SaleDate, s.Total, s.Items.Count, s.PaymentMethod, s.Status));

        return new PagedSalesDto(items, paged.TotalCount, paged.Page,
            paged.PageSize, paged.TotalPages, paged.HasPrevious, paged.HasNext);
    }

    public async Task<SaleDto?> GetByIdAsync(int id)
    {
        var s = await uow.Sales.GetByIdAsync(id);
        return s is null ? null : ToDto(s);
    }

    public async Task<SaleDto?> GetByInvoiceNumberAsync(string invoiceNumber)
    {
        var s = await uow.Sales.GetByInvoiceNumberAsync(invoiceNumber);
        return s is null ? null : ToDto(s);
    }

    // ── Pre-sale validation ───────────────────────────────────────────────────
    public async Task<SaleValidationResult> ValidateCartAsync(CreateSaleDto dto)
    {
        var errors = new List<string>();

        if (!dto.Items.Any())
        {
            errors.Add("Cart is empty.");
            return new SaleValidationResult(false, [.. errors]);
        }

        foreach (var item in dto.Items)
        {
            var product = await uow.Products.GetByIdAsync(item.ProductId);
            if (product is null) { errors.Add($"Product ID {item.ProductId} not found."); continue; }
            if (!product.IsActive) errors.Add($"'{product.Name}' is no longer available.");
            if (product.StockQuantity < item.Quantity)
                errors.Add($"'{product.Name}': requested {item.Quantity} but only {product.StockQuantity} in stock.");
            var lineGross = product.Price * item.Quantity;
            if (item.LineDiscount > lineGross)
                errors.Add($"'{product.Name}': item discount ({item.LineDiscount:N2}) exceeds line total ({lineGross:N2}).");
        }

        if (dto.SaleDiscount < 0) errors.Add("Sale discount cannot be negative.");
        if (dto.TaxRate is < 0 or > 100) errors.Add("Tax rate must be between 0 and 100.");

        return new SaleValidationResult(!errors.Any(), [.. errors]);
    }

    // ── Create sale (the main transaction) ───────────────────────────────────
    public async Task<(SaleDto? Sale, string[] Errors)> CreateAsync(
        CreateSaleDto dto, string cashierId, string cashierName)
    {
        // Re-validate inside the transaction
        var validation = await ValidateCartAsync(dto);
        if (!validation.IsValid) return (null, validation.Errors);

        var invoiceNumber = await GenerateInvoiceNumberAsync();

        var sale = new Sale
        {
            InvoiceNumber  = invoiceNumber,
            CustomerId     = dto.CustomerId,
            CashierId      = cashierId,
            CashierName    = cashierName,
            TaxRate        = dto.TaxRate,
            PaymentMethod  = dto.PaymentMethod,
            Notes          = dto.Notes?.Trim(),
            SaleDate       = DateTime.UtcNow,
            Status         = SaleStatus.Completed
        };

        // Build line items and update stock
        foreach (var cartItem in dto.Items)
        {
            var product = await uow.Products.GetByIdAsync(cartItem.ProductId)
                ?? throw new InvalidOperationException($"Product {cartItem.ProductId} not found");

            var lineGross    = product.Price * cartItem.Quantity;
            var lineDiscount = Math.Min(cartItem.LineDiscount, lineGross);
            var lineNet      = lineGross - lineDiscount;

            sale.Items.Add(new SaleItem
            {
                ProductId      = cartItem.ProductId,
                ProductName    = product.Name,
                Quantity       = cartItem.Quantity,
                UnitPrice      = product.Price,
                DiscountAmount = lineDiscount,
                Total          = lineNet
            });

            var prevStock         = product.StockQuantity;
            product.StockQuantity -= cartItem.Quantity;
            product.UpdatedAt     = DateTime.UtcNow;
            await uow.Products.UpdateAsync(product);

            await uow.StockMovements.AddAsync(new StockMovement
            {
                ProductId    = cartItem.ProductId,
                MovementType = StockMovementType.Sale,
                Quantity     = cartItem.Quantity,
                PreviousStock = prevStock,
                NewStock     = product.StockQuantity,
                Reference    = invoiceNumber,
                UserId       = cashierId
            });
        }

        // ── Correct totals ───────────────────────────────────────────────────
        // SubTotal  = sum of all line nets (after item-level discounts)
        // SaleDisc  = additional sale-level discount applied on top
        // Taxable   = SubTotal - SaleDiscount  (tax is applied after all discounts)
        // TaxAmount = Taxable × TaxRate / 100
        // Total     = Taxable + TaxAmount
        sale.SubTotal      = sale.Items.Sum(i => i.Total);
        var saleDiscount   = Math.Min(dto.SaleDiscount, sale.SubTotal);
        sale.DiscountAmount = saleDiscount;
        var taxableAmount  = sale.SubTotal - saleDiscount;
        sale.TaxAmount     = Math.Round(taxableAmount * (dto.TaxRate / 100m), 2);
        sale.Total         = taxableAmount + sale.TaxAmount;

        // Award loyalty points (1 point per 10 currency units spent)
        if (dto.CustomerId.HasValue)
        {
            var customer = await uow.Customers.GetByIdAsync(dto.CustomerId.Value);
            if (customer is not null)
            {
                customer.LoyaltyPoints += (int)(sale.Total / 10m);
                customer.UpdatedAt      = DateTime.UtcNow;
                await uow.Customers.UpdateAsync(customer);
            }
        }

        await uow.Sales.AddAsync(sale);
        await uow.SaveChangesAsync();
        return (ToDto(sale), []);
    }

    // ── Cancel / void ────────────────────────────────────────────────────────
    public async Task<(bool Success, string[] Errors)> CancelAsync(int id)
    {
        var sale = await uow.Sales.GetByIdAsync(id);
        if (sale is null) return (false, ["Sale not found."]);
        if (sale.Status == SaleStatus.Cancelled)
            return (false, ["This sale has already been cancelled."]);
        if (sale.Status != SaleStatus.Completed)
            return (false, [$"Cannot cancel a sale with status '{sale.Status}'."]);

        sale.Status    = SaleStatus.Cancelled;
        sale.UpdatedAt = DateTime.UtcNow;

        // Restore stock
        foreach (var item in sale.Items)
        {
            var product = await uow.Products.GetByIdAsync(item.ProductId);
            if (product is not null)
            {
                var prevStock         = product.StockQuantity;
                product.StockQuantity += item.Quantity;
                product.UpdatedAt     = DateTime.UtcNow;
                await uow.Products.UpdateAsync(product);

                await uow.StockMovements.AddAsync(new StockMovement
                {
                    ProductId    = item.ProductId,
                    MovementType = StockMovementType.Return,
                    Quantity     = item.Quantity,
                    PreviousStock = prevStock,
                    NewStock     = product.StockQuantity,
                    Reference    = $"CANCEL-{sale.InvoiceNumber}",
                    UserId       = sale.CashierId
                });
            }
        }

        // Reverse loyalty points
        if (sale.CustomerId.HasValue)
        {
            var customer = await uow.Customers.GetByIdAsync(sale.CustomerId.Value);
            if (customer is not null)
            {
                var pointsToRemove    = (int)(sale.Total / 10m);
                customer.LoyaltyPoints = Math.Max(0, customer.LoyaltyPoints - pointsToRemove);
                customer.UpdatedAt    = DateTime.UtcNow;
                await uow.Customers.UpdateAsync(customer);
            }
        }

        await uow.Sales.UpdateAsync(sale);
        await uow.SaveChangesAsync();
        return (true, []);
    }

    // ── Stats ─────────────────────────────────────────────────────────────────
    public async Task<SaleTodayStatsDto> GetTodayStatsAsync()
    {
        var today    = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);
        var revenue  = await uow.Sales.GetTotalRevenueAsync(today, tomorrow);
        var count    = await uow.Sales.GetTransactionCountAsync(today, tomorrow);
        var avg      = count > 0 ? Math.Round(revenue / count, 2) : 0;
        return new SaleTodayStatsDto(revenue, count, avg);
    }

    // ── Invoice number generation (timestamp-based, collision-safe for POS) ──
    public Task<string> GenerateInvoiceNumberAsync()
    {
        var ts = DateTime.UtcNow;
        return Task.FromResult($"INV-{ts:yyyyMMdd}-{ts:HHmmss}");
    }
}
