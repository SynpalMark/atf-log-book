namespace AtfLogBook.Models;

/// <summary>
/// One current row from atf.LogBook, used by the edit page.
/// </summary>
public sealed class LogBookEntry
{
    public long InventoryId { get; set; }
    public long ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ManufactureName { get; set; } = "";
    public string? Caliber { get; set; }
    public string TypeCode { get; set; } = "";
    public string ModelName { get; set; } = "";
    public string? SerialNumber { get; set; }
    public string StatusName { get; set; } = "";
    public DateOnly? ApprovalDate { get; set; }
    public int? InvLocBoxNumber { get; set; }
    public DateOnly? AcquireDate { get; set; }
    public string? AcquiredFromName { get; set; }
    public string? AcquiredFromFFL { get; set; }
    public long? InvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public DateOnly? InvoiceDate { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerAddress { get; set; }
    public int? CustomerTypeId { get; set; }
    public string? FflDealerName { get; set; }
    public string? FflNumber { get; set; }
    public string? BookComment { get; set; }
    public string CreateByName { get; set; } = "";
}
