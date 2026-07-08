using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using POS.Domain.Interfaces;
using POS.Infrastructure.Data;

namespace POS.Infrastructure.Repositories;

public class Repository<T>(AppDbContext context) : IRepository<T> where T : class
{
    protected readonly DbSet<T> _set = context.Set<T>();

    public virtual async Task<T?> GetByIdAsync(int id) => await _set.FindAsync(id);
    public async Task<IEnumerable<T>> GetAllAsync() => await _set.ToListAsync();
    public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
        => await _set.Where(predicate).ToListAsync();
    public async Task<T> AddAsync(T entity) { await _set.AddAsync(entity); return entity; }
    public async Task AddRangeAsync(IEnumerable<T> entities) => await _set.AddRangeAsync(entities);
    public Task UpdateAsync(T entity) { _set.Update(entity); return Task.CompletedTask; }
    public Task DeleteAsync(T entity) { _set.Remove(entity); return Task.CompletedTask; }
    public async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null)
        => predicate is null ? await _set.CountAsync() : await _set.CountAsync(predicate);
}
