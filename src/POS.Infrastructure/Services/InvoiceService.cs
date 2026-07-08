using Microsoft.Extensions.Configuration;
using POS.Application.DTOs;
using POS.Application.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace POS.Infrastructure.Services;

public class InvoiceService(IConfiguration config) : IInvoiceService
{
    private string ShopName    => config["Shop:Name"]      ?? "ShopPOS";
    private string ShopAddress => config["Shop:Address"]   ?? string.Empty;
    private string ShopPhone   => config["Shop:Phone"]     ?? string.Empty;
    private string ShopEmail   => config["Shop:Email"]     ?? string.Empty;
    private string ShopTaxNo   => config["Shop:TaxNumber"] ?? string.Empty;

    public Task<byte[]> GeneratePdfAsync(SaleDto sale)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text(ShopName).Bold().FontSize(22).FontColor(Colors.Blue.Medium);
                            if (!string.IsNullOrEmpty(ShopAddress))
                                c.Item().Text(ShopAddress).FontSize(9).FontColor(Colors.Grey.Medium);
                            if (!string.IsNullOrEmpty(ShopPhone))
                                c.Item().Text(ShopPhone).FontSize(9).FontColor(Colors.Grey.Medium);
                            if (!string.IsNullOrEmpty(ShopEmail))
                                c.Item().Text(ShopEmail).FontSize(9).FontColor(Colors.Grey.Medium);
                            if (!string.IsNullOrEmpty(ShopTaxNo))
                                c.Item().Text($"Tax No: {ShopTaxNo}").FontSize(9).FontColor(Colors.Grey.Medium);
                        });
                        row.RelativeItem().AlignRight().Column(c =>
                        {
                            c.Item().Text("INVOICE").Bold().FontSize(18);
                            c.Item().Text($"#{sale.InvoiceNumber}").FontSize(12).FontColor(Colors.Blue.Medium);
                        });
                    });
                    col.Item().PaddingTop(5).LineHorizontal(1).LineColor(Colors.Blue.Medium);
                });

                page.Content().PaddingTop(10).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Bill To:").Bold();
                            c.Item().Text(sale.CustomerName ?? "Walk-in Customer");
                        });
                        row.RelativeItem().AlignRight().Column(c =>
                        {
                            c.Item().Text($"Date: {sale.SaleDate:dd MMM yyyy}");
                            c.Item().Text($"Cashier: {sale.CashierName}");
                            c.Item().Text($"Payment: {sale.PaymentMethod}");
                        });
                    });

                    col.Item().PaddingTop(15).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(30);
                            cols.RelativeColumn(3);
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Blue.Medium).Padding(5).Text("#").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Blue.Medium).Padding(5).Text("Product").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Blue.Medium).Padding(5).Text("Qty").Bold().FontColor(Colors.White).AlignRight();
                            header.Cell().Background(Colors.Blue.Medium).Padding(5).Text("Price").Bold().FontColor(Colors.White).AlignRight();
                            header.Cell().Background(Colors.Blue.Medium).Padding(5).Text("Disc.").Bold().FontColor(Colors.White).AlignRight();
                            header.Cell().Background(Colors.Blue.Medium).Padding(5).Text("Total").Bold().FontColor(Colors.White).AlignRight();
                        });

                        int i = 1;
                        foreach (var item in sale.Items)
                        {
                            var bg = i % 2 == 0 ? Colors.Grey.Lighten4 : Colors.White;
                            table.Cell().Background(bg).Padding(5).Text(i.ToString());
                            table.Cell().Background(bg).Padding(5).Text(item.ProductName);
                            table.Cell().Background(bg).Padding(5).Text(item.Quantity.ToString()).AlignRight();
                            table.Cell().Background(bg).Padding(5).Text($"{item.UnitPrice:F2}").AlignRight();
                            table.Cell().Background(bg).Padding(5).Text($"{item.LineDiscount:F2}").AlignRight();
                            table.Cell().Background(bg).Padding(5).Text($"{item.LineTotal:F2}").AlignRight();
                            i++;
                        }
                    });

                    col.Item().PaddingTop(10).AlignRight().Column(totals =>
                    {
                        totals.Item().Row(r => { r.ConstantItem(120).Text("Subtotal:"); r.ConstantItem(80).Text($"{sale.SubTotal:F2}").AlignRight(); });
                        if (sale.SaleDiscount > 0)
                            totals.Item().Row(r => { r.ConstantItem(120).Text("Discount:"); r.ConstantItem(80).Text($"-{sale.SaleDiscount:F2}").AlignRight().FontColor(Colors.Red.Medium); });
                        totals.Item().Row(r => { r.ConstantItem(120).Text($"Tax ({sale.TaxRate}%):"); r.ConstantItem(80).Text($"{sale.TaxAmount:F2}").AlignRight(); });
                        totals.Item().LineHorizontal(1).LineColor(Colors.Blue.Medium);
                        totals.Item().Row(r => { r.ConstantItem(120).Text("TOTAL:").Bold().FontSize(12); r.ConstantItem(80).Text($"{sale.Total:F2}").AlignRight().Bold().FontSize(12).FontColor(Colors.Blue.Medium); });
                    });
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Thank you for your business! ").FontColor(Colors.Grey.Medium);
                    t.Span($"Generated: {DateTime.Now:dd MMM yyyy HH:mm}").FontColor(Colors.Grey.Medium);
                });
            });
        });

        return Task.FromResult(doc.GeneratePdf());
    }
}
