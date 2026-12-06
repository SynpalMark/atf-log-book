namespace AtfLogBook.Models;

public sealed class VendorOption
{
    public long VendorId { get; set; }
    public string VendorName { get; set; } = "";
}

public sealed class LocationOption
{
    public int LocationId { get; set; }
    public string LocationName { get; set; } = "";
}

public sealed class ManufacturerOption
{
    public long ManufactureId { get; set; }
    public string ManufactureName { get; set; } = "";
}

public sealed class ProductOption
{
    public long ProductId { get; set; }
    public string ProductName { get; set; } = "";
}

public sealed class AcquisitionOption
{
    public long AcquisitionId { get; set; }
    public string? ApprovalDate { get; set; }
    public string VendorName { get; set; } = "";

    public string Label =>
        string.IsNullOrWhiteSpace(ApprovalDate)
            ? $"{AcquisitionId} · {VendorName}"
            : $"{AcquisitionId} · {LogBookRow.BookDate(ApprovalDate, blank: true)} · {VendorName}";
}

public sealed class AcquisitionDetailLine
{
    public long DetailId { get; set; }
    public long ProductId { get; set; }
    public string ItemName { get; set; } = "";
    public decimal ItemQuantity { get; set; }
    public decimal ItemPerAmount { get; set; }
}
