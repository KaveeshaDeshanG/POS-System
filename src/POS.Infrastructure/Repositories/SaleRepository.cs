using Microsoft.EntityFrameworkCore;
using POS.Domain.Common;
using POS.Domain.Entities;
using POS.Domain.Enums;
using POS.Domain.Interfaces;
using POS.Infrastructure.Data;

namespace POS.Infrastructure.Repositories;

public class SaleRepository(AppDbContext context)
    : Repository<Sale>(context), ISaleRepository
{
    private IQueryable<Sale> WithIncludes =>
        context.Sales
            .Include(s => s.Customer)
            .Include(s => s.Items)
                .ThenInclude(i => i.Product);

    public async Task<Sale?> GetByInvoiceNumberAsync(string invoiceNumber)
        => await WithIncludes.FirstOrDefaultAsync(s => s.InvoiceNumber == invoiceNumber);

    public async Task<decimal> GetTotalRevenueAsync(DateTime? from = null, DateTime? to = null)
    {
        var q = context.Sales.Where(s => s.Status == SaleStatus.Completed);
        if (from.HasValue) q = q.Where(s => s.SaleDate >= from.Value);
        if (to.HasValue)   q = q.Where(s => s.SaleDate < to.Value);
        return await q.SumAsync(s => s.Total);
    }

    public async Task<int> GetTransactionCountAsync(DateTime? from = null, DateTime? to = null)
    {
        var q = context.Sales.Where(s => s.Status == SaleStatus.Completed);
        if (from.HasValue) q = q.Where(s => s.SaleDate >= from.Value);
        if (to.HasValue)   q = q.Where(s => s.SaleDate < to.Value);
        return await q.CountAsync();
    }

    public async Task<PagedResult<Sale>> GetPagedAsync(
        SaleQuery query, CancellationToken ct = default)
    {
        var q = WithIncludes.AsQueryable();

        // ── Filters ────────────────────────────────────────────────────────────
        if (query.From.HasValue)
            q = q.Where(s => s.SaleDate >= query.From.Value);
        if (query.To.HasValue)
            q = q.Where(s => s.SaleDate <= query.To.Value.Date.AddDays(1).AddSeconds(-1));
        if (query.CustomerId.HasValue)
            q = q.Where(s => s.CustomerId == query.CustomerId.Value);
        if (query.Status.HasValue)
            q = q.Where(s => s.Status == query.Status.Value);
        if (query.PaymentMethod.HasValue)
            q = q.Where(s => s.PaymentMethod == query.PaymentMethod.Value);
        if (!string.IsNullOrWhiteSpace(query.InvoiceSearch))
        {
            var term = query.InvoiceSearch.Trim().ToLower();
            q = q.Where(s =>
                s.InvoiceNumber.ToLower().Contains(term) ||
                (s.Customer != null && s.Customer.Name.ToLower().Contains(term)) ||
                s.CashierName.ToLower().Contains(term));
        }

        q = q.OrderByDescending(s => s.SaleDate);

        // ── Paginate ───────────────────────────────────────────────────────────
        var total      = await q.CountAsync(ct);
        var page       = Math.Max(1, query.Page);
        var pageSize   = Math.Clamp(query.PageSize, 1, 100);
        var totalPages = total == 0 ? 1 : (int)Math.Ceiling(total / (double)pageSize);
        page           = Math.Min(page, totalPages);

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<Sale>(
            items, total, page, pageSize, totalPages,
            page > 1, page < totalPages);
    }

    // Override GetByIdAsync to include related data
    public override async Task<Sale?> GetByIdAsync(int id)
        => await WithIncludes.FirstOrDefaultAsync(s => s.Id == id);
}
