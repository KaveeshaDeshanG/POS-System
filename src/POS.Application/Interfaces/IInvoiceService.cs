using POS.Application.DTOs;

namespace POS.Application.Interfaces;

public interface IInvoiceService
{
    Task<byte[]> GeneratePdfAsync(SaleDto sale);
}
