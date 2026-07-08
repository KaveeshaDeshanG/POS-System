using POS.Domain.Entities;
using POS.Domain.Interfaces;
using POS.Infrastructure.Data;

namespace POS.Infrastructure.Repositories;

public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    private IProductRepository?             _products;
    private ISaleRepository?                _sales;
    private IRepository<Category>?          _categories;
    private IRepository<Customer>?          _customers;
    private IRepository<SaleItem>?          _saleItems;
    private IRepository<StockMovement>?     _stockMovements;
    private IRepository<AuditLog>?          _auditLogs;

    public IProductRepository           Products       => _products       ??= new ProductRepository(context);
    public ISaleRepository              Sales          => _sales          ??= new SaleRepository(context);
    public IRepository<Category>        Categories     => _categories     ??= new Repository<Category>(context);
    public IRepository<Customer>        Customers      => _customers      ??= new Repository<Customer>(context);
    public IRepository<SaleItem>        SaleItems      => _saleItems      ??= new Repository<SaleItem>(context);
    public IRepository<StockMovement>   StockMovements => _stockMovements ??= new Repository<StockMovement>(context);
    public IRepository<AuditLog>        AuditLogs      => _auditLogs      ??= new Repository<AuditLog>(context);

    public async Task<int> SaveChangesAsync() => await context.SaveChangesAsync();
    public void ClearTracking() => context.ChangeTracker.Clear();
    public void Dispose() => context.Dispose();
}
