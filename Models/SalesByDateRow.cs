namespace AtfLogBook.Models;

/// <summary>
/// One invoice from atf.Web_SalesByDateRange. Nested names match the JSON.
/// </summary>
public sealed class SalesByDateRow
{
    public long InvoiceId { get; set; }
    public string? InvoiceUID { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? InvoiceDate { get; set; }
    public decimal? ShippingAmount { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? InvoiceTotalAmount { get; set; }
    public long? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string? FflDealerName { get; set; }
    public string? FflNumber { get; set; }
    public List<SalesDetailRow> DetailJson { get; set; } = [];

    public IEnumerable<SalesDetailRow> Firearms =>
        DetailJson.Where(line => !string.IsNullOrWhiteSpace(line.SerialNumber));

    public string InvoiceLabel =>
        string.IsNullOrWhiteSpace(InvoiceNumber) ? InvoiceId.ToString() : InvoiceNumber;

    public string DateLabel => LogBookRow.BookDate(InvoiceDate, blank: true);

    public string TotalLabel => Money(InvoiceTotalAmount);

    public string ShippingLabel => Money(ShippingAmount);

    public string DiscountLabel => Money(DiscountAmount);

    public static string Money(decimal? amount) =>
        amount is null ? "" : amount.Value.ToString("C");
}

public sealed class SalesDetailRow
{
    public long? ProductId { get; set; }
    public string? ProductName { get; set; }
    public int? Quantity { get; set; }
    public decimal? PerPrice { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? DetailTotalAmount { get; set; }
    public string? SerialNumber { get; set; }
    public List<SalesInventoryJson> Iv { get; set; } = [];

    public long? InventoryId =>
        Iv.Select(item => item.InventoryId).FirstOrDefault(id => id is not null);

    public string PriceLabel => SalesByDateRow.Money(PerPrice);

    public string AmountLabel => SalesByDateRow.Money(DetailTotalAmount);

    public string DiscountLabel => SalesByDateRow.Money(DiscountAmount);
}

public sealed class SalesInventoryJson
{
    public long? InventoryId { get; set; }
}
