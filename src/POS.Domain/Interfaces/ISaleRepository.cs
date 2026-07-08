using POS.Domain.Common;
using POS.Domain.Entities;

namespace POS.Domain.Interfaces;

public interface ISaleRepository : IRepository<Sale>
{
    Task<PagedResult<Sale>>   GetPagedAsync(SaleQuery query, CancellationToken ct = default);
    Task<Sale?>               GetByInvoiceNumberAsync(string invoiceNumber);
    Task<decimal>             GetTotalRevenueAsync(DateTime? from = null, DateTime? to = null);
    Task<int>                 GetTransactionCountAsync(DateTime? from = null, DateTime? to = null);
}
