namespace POS.Domain.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IProductRepository              Products       { get; }
    ISaleRepository                 Sales          { get; }
    IRepository<Entities.Category>  Categories     { get; }
    IRepository<Entities.Customer>  Customers      { get; }
    IRepository<Entities.SaleItem>  SaleItems      { get; }
    IRepository<Entities.StockMovement> StockMovements { get; }
    IRepository<Entities.AuditLog> AuditLogs { get; }
    Task<int> SaveChangesAsync();

    // Drops all currently tracked entities without persisting them — used by
    // bulk-import chunking to discard a failed chunk before retrying row-by-row.
    void ClearTracking();
}
