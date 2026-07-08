using POS.Application.DTOs;
using POS.Application.Interfaces;
using POS.Domain.Entities;
using POS.Domain.Interfaces;

namespace POS.Application.Services;

public class CustomerService(IUnitOfWork uow) : ICustomerService
{
    private static CustomerDto ToDto(Customer c) =>
        new(c.Id, c.Name, c.Email, c.Phone, c.Address, c.LoyaltyPoints, c.IsActive);

    public async Task<IEnumerable<CustomerDto>> GetAllAsync()
    {
        var all = await uow.Customers.GetAllAsync();
        return all.Where(c => c.IsActive).Select(ToDto);
    }

    public async Task<CustomerDto?> GetByIdAsync(int id)
    {
        var c = await uow.Customers.GetByIdAsync(id);
        return c is null ? null : ToDto(c);
    }

    public async Task<IEnumerable<CustomerDto>> SearchAsync(string query)
    {
        var q = query.ToLower();
        var all = await uow.Customers.FindAsync(c =>
            c.IsActive && (c.Name.ToLower().Contains(q) ||
            (c.Phone != null && c.Phone.Contains(q)) ||
            (c.Email != null && c.Email.ToLower().Contains(q))));
        return all.Select(ToDto);
    }

    public async Task<CustomerDto> CreateAsync(CreateCustomerDto dto)
    {
        var entity = new Customer { Name = dto.Name, Email = dto.Email, Phone = dto.Phone, Address = dto.Address };
        await uow.Customers.AddAsync(entity);
        await uow.SaveChangesAsync();
        return ToDto(entity);
    }

    public async Task<CustomerDto?> UpdateAsync(int id, UpdateCustomerDto dto)
    {
        var entity = await uow.Customers.GetByIdAsync(id);
        if (entity is null) return null;
        entity.Name = dto.Name; entity.Email = dto.Email;
        entity.Phone = dto.Phone; entity.Address = dto.Address;
        entity.IsActive = dto.IsActive; entity.UpdatedAt = DateTime.UtcNow;
        await uow.Customers.UpdateAsync(entity);
        await uow.SaveChangesAsync();
        return ToDto(entity);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await uow.Customers.GetByIdAsync(id);
        if (entity is null) return false;
        entity.IsActive = false; entity.UpdatedAt = DateTime.UtcNow;
        await uow.Customers.UpdateAsync(entity);
        await uow.SaveChangesAsync();
        return true;
    }
}
