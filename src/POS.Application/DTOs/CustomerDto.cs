namespace POS.Application.DTOs;

public record CustomerDto(int Id, string Name, string? Email, string? Phone, string? Address, int LoyaltyPoints, bool IsActive);
public record CreateCustomerDto(string Name, string? Email, string? Phone, string? Address);
public record UpdateCustomerDto(string Name, string? Email, string? Phone, string? Address, bool IsActive);
