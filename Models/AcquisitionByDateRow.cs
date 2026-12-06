namespace AtfLogBook.Models;

/// <summary>
/// One firearm from atf.Web_AcquisitionsByDateRange. Nested names match FOR JSON AUTO.
/// </summary>
public sealed class AcquisitionByDateRow
{
    public long InventoryId { get; set; }
    public long ReceiveId { get; set; }
    public long ReceiveDetailId { get; set; }
    public long ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string SerialNumber { get; set; } = "";
    public List<AcquisitionReceiveJson> Rv { get; set; } = [];

    public bool IsFirearm => !string.IsNullOrWhiteSpace(SerialNumber);

    public string? ReceiveDate => Rv.FirstOrDefault()?.ReceiveDate;

    public long? VendorId => Rv.FirstOrDefault()?.VendorId;

    public decimal? PerPrice => Rv.FirstOrDefault()?.Rd.FirstOrDefault()?.PerPrice;

    public string VendorName =>
        Rv.FirstOrDefault()?.Rd.FirstOrDefault()?.Cv.FirstOrDefault()?.VendorName ?? "";

    public string DateLabel => LogBookRow.BookDate(ReceiveDate, blank: true);

    public string PriceLabel => PerPrice is null ? "" : PerPrice.Value.ToString("C");
}

public sealed class AcquisitionReceiveJson
{
    public string? ReceiveDate { get; set; }
    public long? VendorId { get; set; }
    public List<AcquisitionReceiveDetailJson> Rd { get; set; } = [];
}

public sealed class AcquisitionReceiveDetailJson
{
    public decimal? PerPrice { get; set; }
    public List<AcquisitionVendorJson> Cv { get; set; } = [];
}

public sealed class AcquisitionVendorJson
{
    public string? VendorName { get; set; }
}
