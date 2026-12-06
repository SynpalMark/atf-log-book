using AtfLogBook.Models;

namespace AtfLogBook.Services;

public static class OpsAction
{
    public const string CheckIn = "CheckIn";
    public const string Acquisition = "Acquisition";
    public const string Product = "Product";
}

public interface IOpsRepository
{
    Task<IReadOnlyList<VendorOption>> GetVendorsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<LocationOption>> GetLocationsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<ManufacturerOption>> GetManufacturersAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AcquisitionOption>> GetRecentAcquisitionsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AcquisitionDetailLine>> GetAcquisitionDetailsAsync(long acquisitionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductOption>> SearchProductsAsync(string query, CancellationToken cancellationToken);
    Task<long> CreateAcquisitionAsync(long vendorId, DateOnly approvalDate, IReadOnlyList<(long ProductId, int Quantity, decimal PerPrice)> lines, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> CheckInAsync(long acquisitionId, DateOnly receiveDate, int locationId, string invoiceNumber, decimal invoiceAmount, IReadOnlyList<(long ProductId, int Quantity, decimal PerPrice, IReadOnlyList<string> Serials)> lines, CancellationToken cancellationToken);
    Task<long> AddProductAsync(ProductDraft draft, CancellationToken cancellationToken);
}

public sealed class ProductDraft
{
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
}
