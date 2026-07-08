using FluentValidation;
using POS.Application.DTOs;

namespace POS.Application.Validators;

public class CreateSaleValidator : AbstractValidator<CreateSaleDto>
{
    public CreateSaleValidator()
    {
        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Cart cannot be empty. Add at least one product.")
            .Must(items => items.Count <= 100).WithMessage("A single sale cannot exceed 100 line items.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).GreaterThan(0).WithMessage("Invalid product.");
            item.RuleFor(i => i.Quantity).GreaterThan(0).WithMessage("Quantity must be at least 1.")
                .LessThanOrEqualTo(9999).WithMessage("Quantity cannot exceed 9,999.");
            item.RuleFor(i => i.LineDiscount).GreaterThanOrEqualTo(0).WithMessage("Item discount cannot be negative.");
        });

        RuleFor(x => x.SaleDiscount)
            .GreaterThanOrEqualTo(0).WithMessage("Sale discount cannot be negative.");

        RuleFor(x => x.TaxRate)
            .InclusiveBetween(0, 100).WithMessage("Tax rate must be between 0% and 100%.");

        RuleFor(x => x.Notes)
            .MaximumLength(500).WithMessage("Notes cannot exceed 500 characters.")
            .When(x => x.Notes is not null);
    }
}
