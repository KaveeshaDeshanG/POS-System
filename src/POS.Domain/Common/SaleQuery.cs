using POS.Domain.Enums;

namespace POS.Domain.Common;

public record SaleQuery(
    DateTime?     From          = null,
    DateTime?     To            = null,
    int?          CustomerId    = null,
    string?       InvoiceSearch = null,
    SaleStatus?   Status        = null,
    PaymentMethod? PaymentMethod = null,
    int           Page          = 1,
    int           PageSize      = 25);