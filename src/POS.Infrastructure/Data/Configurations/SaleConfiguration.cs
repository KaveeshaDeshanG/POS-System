using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POS.Domain.Entities;

namespace POS.Infrastructure.Data.Configurations;

public class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.Property(s => s.InvoiceNumber).IsRequired().HasMaxLength(50);
        builder.Property(s => s.CashierId).IsRequired().HasMaxLength(450);
        builder.Property(s => s.CashierName).IsRequired().HasMaxLength(200);
        builder.Property(s => s.Notes).HasMaxLength(500);
        builder.Property(s => s.SubTotal).HasColumnType("decimal(18,2)");
        builder.Property(s => s.TaxAmount).HasColumnType("decimal(18,2)");
        builder.Property(s => s.DiscountAmount).HasColumnType("decimal(18,2)");
        builder.Property(s => s.Total).HasColumnType("decimal(18,2)");
        builder.Property(s => s.TaxRate).HasColumnType("decimal(5,2)");

        builder.HasIndex(s => s.InvoiceNumber).IsUnique();
        builder.HasIndex(s => s.SaleDate);
        builder.HasIndex(s => s.Status);
        builder.HasIndex(s => s.CustomerId);
        builder.HasIndex(s => s.CashierId);

        builder.HasOne(s => s.Customer)
            .WithMany(c => c.Sales)
            .HasForeignKey(s => s.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
