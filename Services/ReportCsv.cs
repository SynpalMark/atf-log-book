using System.Globalization;
using System.Text;
using AtfLogBook.Models;

namespace AtfLogBook.Services;

public static class ReportCsv
{
    public static byte[] Sales(IReadOnlyList<SalesByDateRow> invoices)
    {
        var csv = new StringBuilder();
        csv.Append('\uFEFF');
        csv.AppendLine(string.Join(",",
            "Invoice Date",
            "Invoice Number",
            "Invoice Id",
            "Customer",
            "Transferred To",
            "FFL",
            "Shipping",
            "Invoice Discount",
            "Invoice Total",
            "Product",
            "Serial Number",
            "Qty",
            "Price",
            "Line Discount",
            "Line Amount",
            "Inventory Id"));

        foreach (var invoice in invoices)
        {
            if (invoice.DetailJson.Count == 0)
            {
                WriteSale(csv, invoice, null);
                continue;
            }

            foreach (var line in invoice.DetailJson)
                WriteSale(csv, invoice, line);
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    public static byte[] Acquisitions(IEnumerable<AcquisitionByDateRow> firearms)
    {
        var csv = new StringBuilder();
        csv.Append('\uFEFF');
        csv.AppendLine("Received,Vendor,Firearm,Serial Number,Cost");

        foreach (var line in firearms)
        {
            csv.Append(Cell(line.DateLabel)).Append(',');
            csv.Append(Cell(line.VendorName)).Append(',');
            csv.Append(Cell(line.ProductName)).Append(',');
            csv.Append(Cell(line.SerialNumber)).Append(',');
            csv.Append(Money(line.PerPrice));
            csv.AppendLine();
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    private static void WriteSale(StringBuilder csv, SalesByDateRow invoice, SalesDetailRow? line)
    {
        csv.Append(Cell(invoice.DateLabel)).Append(',');
        csv.Append(Cell(invoice.InvoiceLabel)).Append(',');
        csv.Append(invoice.InvoiceId.ToString(CultureInfo.InvariantCulture)).Append(',');
        csv.Append(Cell(invoice.CustomerName)).Append(',');
        csv.Append(Cell(invoice.FflDealerName)).Append(',');
        csv.Append(Cell(invoice.FflNumber)).Append(',');
        csv.Append(Money(invoice.ShippingAmount)).Append(',');
        csv.Append(Money(invoice.DiscountAmount)).Append(',');
        csv.Append(Money(invoice.InvoiceTotalAmount)).Append(',');
        csv.Append(Cell(line?.ProductName)).Append(',');
        csv.Append(Cell(line?.SerialNumber)).Append(',');
        csv.Append(line?.Quantity?.ToString(CultureInfo.InvariantCulture) ?? "").Append(',');
        csv.Append(Money(line?.PerPrice)).Append(',');
        csv.Append(Money(line?.DiscountAmount)).Append(',');
        csv.Append(Money(line?.DetailTotalAmount)).Append(',');
        csv.Append(line?.InventoryId?.ToString(CultureInfo.InvariantCulture) ?? "");
        csv.AppendLine();
    }

    private static string Money(decimal? amount) =>
        amount is null ? "" : amount.Value.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Cell(string? value)
    {
        var text = value ?? "";
        if (text.Contains('"') || text.Contains(',') || text.Contains('\n') || text.Contains('\r'))
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        return text;
    }
}
