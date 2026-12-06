using AtfLogBook.Models;

namespace AtfLogBook.Services.Json;

/// <summary>
/// The whole demo database as one JSON document (context/logbook.json).
/// </summary>
public sealed class DemoData
{
    public int SchemaVersion { get; set; } = 1;
    public Counters Next { get; set; } = new();
    public List<VendorRecord> Vendors { get; set; } = [];
    public List<LocationOption> Locations { get; set; } = [];
    public List<ManufacturerOption> Manufacturers { get; set; } = [];
    public List<ProductRecord> Products { get; set; } = [];
    public List<CustomerTypeOption> CustomerTypes { get; set; } = [];
    public List<CustomerProfile> Customers { get; set; } = [];
    public List<AcquisitionRecord> Acquisitions { get; set; } = [];
    public List<ReceiptRecord> Receipts { get; set; } = [];
    public List<InvoiceRecord> Invoices { get; set; } = [];

    /// <summary>The firearms log. Each row keeps its own older versions in LogChangesJson.</summary>
    public List<LogBookRow> Entries { get; set; } = [];
}

/// <summary>Next ids to hand out. Plain counters replace the database identity columns.</summary>
public sealed class Counters
{
    public long InventoryId { get; set; } = 1;
    public long ProductId { get; set; } = 1;
    public long CustomerId { get; set; } = 1;
    public long InvoiceId { get; set; } = 1;
    public long InvoiceDetailId { get; set; } = 1;
    public long AcquisitionId { get; set; } = 1;
    public long AcquisitionDetailId { get; set; } = 1;
    public long ReceiveId { get; set; } = 1;
    public long ReceiveDetailId { get; set; } = 1;
}

public sealed class VendorRecord
{
    public long VendorId { get; set; }
    public string VendorName { get; set; } = "";
    public string? Ffl { get; set; }
}

public sealed class ProductRecord
{
    public long ProductId { get; set; }
    public decimal ProductNumber { get; set; }
    public string ProductPack { get; set; } = "EA";
    public string ProductName { get; set; } = "";
    public string ProductDescription { get; set; } = "";
    public long? ParentProductId { get; set; }
    public int ParentProductQty { get; set; } = 1;
    public bool IsWeb { get; set; }
    public int Quantity { get; set; } = 1;
    public string QuantityName { get; set; } = "Each";
    public long ManufactureId { get; set; }
    public string? ModelName { get; set; }
    public string? TypeCode { get; set; }
    public string? Caliber { get; set; }

    public bool IsFirearm => !string.IsNullOrWhiteSpace(TypeCode);
}

public sealed class AcquisitionRecord
{
    public long AcquisitionId { get; set; }
    public string? ApprovalDate { get; set; }
    public long VendorId { get; set; }
    public List<AcquisitionLineRecord> Lines { get; set; } = [];
}

public sealed class AcquisitionLineRecord
{
    public long DetailId { get; set; }
    public long ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal PerPrice { get; set; }
}

public sealed class ReceiptRecord
{
    public long ReceiveId { get; set; }
    public long AcquisitionId { get; set; }
    public string? ReceiveDate { get; set; }
    public int LocationId { get; set; }
    public string? InvoiceNumber { get; set; }
    public decimal InvoiceAmount { get; set; }
    public List<ReceiptLineRecord> Lines { get; set; } = [];
}

public sealed class ReceiptLineRecord
{
    public long ReceiveDetailId { get; set; }
    public long ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal PerPrice { get; set; }
}

public sealed class InvoiceRecord
{
    public long InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public string? InvoiceDate { get; set; }
    public long CustomerId { get; set; }
    public string? PoNumber { get; set; }
    public decimal ShippingAmount { get; set; }
    public string? FflDealerName { get; set; }
    public string? FflNumber { get; set; }
    public List<InvoiceLineRecord> Lines { get; set; } = [];
}

public sealed class InvoiceLineRecord
{
    public long InvoiceDetailId { get; set; }
    public long ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal PerPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? SerialNumber { get; set; }
    public long? InventoryId { get; set; }
}
