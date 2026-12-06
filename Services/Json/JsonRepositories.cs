using AtfLogBook.Models;

namespace AtfLogBook.Services.Json;

/// <summary>Log book repository over the JSON store.</summary>
public sealed class JsonAtfLogRepository(JsonContextStore store) : IAtfLogRepository
{
    public Task<IReadOnlyList<LogBookRow>> GetLogBookAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LogBookRow>>(store.Read(LedgerOps.LogBook));

    public Task<LogBookEntry?> GetEntryAsync(long inventoryId, CancellationToken cancellationToken) =>
        Task.FromResult(store.Read(data => LedgerOps.GetEntry(data, inventoryId)));

    public Task UpdateEntryAsync(LogBookEntry entry, CancellationToken cancellationToken)
    {
        store.Mutate(data => LedgerOps.UpdateEntry(data, entry));
        return Task.CompletedTask;
    }
}

/// <summary>Acquisitions, check-in and products over the JSON store.</summary>
public sealed class JsonOpsRepository(JsonContextStore store) : IOpsRepository
{
    public Task<IReadOnlyList<VendorOption>> GetVendorsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<VendorOption>>(store.Read(data => data.Vendors
            .OrderBy(v => v.VendorName, StringComparer.OrdinalIgnoreCase)
            .Select(v => new VendorOption { VendorId = v.VendorId, VendorName = v.VendorName })
            .ToList()));

    public Task<IReadOnlyList<LocationOption>> GetLocationsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LocationOption>>(store.Read(data => data.Locations.ToList()));

    public Task<IReadOnlyList<ManufacturerOption>> GetManufacturersAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ManufacturerOption>>(store.Read(data => data.Manufacturers
            .OrderBy(m => m.ManufactureName, StringComparer.OrdinalIgnoreCase).ToList()));

    public Task<IReadOnlyList<AcquisitionOption>> GetRecentAcquisitionsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AcquisitionOption>>(store.Read(data => data.Acquisitions
            .OrderByDescending(a => a.AcquisitionId)
            .Take(50)
            .Select(a => new AcquisitionOption
            {
                AcquisitionId = a.AcquisitionId,
                ApprovalDate = a.ApprovalDate,
                VendorName = data.Vendors.FirstOrDefault(v => v.VendorId == a.VendorId)?.VendorName ?? "",
            })
            .ToList()));

    public Task<IReadOnlyList<AcquisitionDetailLine>> GetAcquisitionDetailsAsync(long acquisitionId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AcquisitionDetailLine>>(store.Read(data =>
            data.Acquisitions.FirstOrDefault(a => a.AcquisitionId == acquisitionId)?.Lines
                .Select(l => new AcquisitionDetailLine
                {
                    DetailId = l.DetailId,
                    ProductId = l.ProductId,
                    ItemName = data.Products.FirstOrDefault(p => p.ProductId == l.ProductId)?.ProductName ?? "",
                    ItemQuantity = l.Quantity,
                    ItemPerAmount = l.PerPrice,
                })
                .ToList() ?? []));

    public Task<IReadOnlyList<ProductOption>> SearchProductsAsync(string query, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ProductOption>>(JsonSearch.Products(store, query));

    public Task<long> CreateAcquisitionAsync(long vendorId, DateOnly approvalDate, IReadOnlyList<(long ProductId, int Quantity, decimal PerPrice)> lines, CancellationToken cancellationToken) =>
        Task.FromResult(store.Mutate(data => LedgerOps.CreateAcquisition(data, vendorId, approvalDate, lines)));

    public Task<IReadOnlyList<string>> CheckInAsync(long acquisitionId, DateOnly receiveDate, int locationId, string invoiceNumber, decimal invoiceAmount, IReadOnlyList<(long ProductId, int Quantity, decimal PerPrice, IReadOnlyList<string> Serials)> lines, CancellationToken cancellationToken) =>
        Task.FromResult(store.Mutate(data =>
            LedgerOps.CheckIn(data, acquisitionId, receiveDate, locationId, invoiceNumber, invoiceAmount, lines)));

    public Task<long> AddProductAsync(ProductDraft draft, CancellationToken cancellationToken) =>
        Task.FromResult(store.Mutate(data => LedgerOps.AddProduct(data, draft)));
}

/// <summary>Customers and invoices over the JSON store.</summary>
public sealed class JsonSalesRepository(JsonContextStore store) : ISalesRepository
{
    public Task<IReadOnlyList<CustomerTypeOption>> GetCustomerTypesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CustomerTypeOption>>(store.Read(data => data.CustomerTypes.ToList()));

    public Task<IReadOnlyList<CustomerOption>> SearchCustomersAsync(string query, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CustomerOption>>(store.Read(data =>
        {
            var q = (query ?? "").Trim();
            return data.Customers
                .Where(c => q.Length == 0
                    || c.CustomerId.ToString() == q
                    || Contains(c.CustomerName, q) || Contains(c.Email, q) || Contains(c.CityName, q))
                .OrderBy(c => c.CustomerName, StringComparer.OrdinalIgnoreCase)
                .Take(25)
                .Select(c => new CustomerOption
                {
                    CustomerId = c.CustomerId,
                    CustomerName = c.CustomerName,
                    Email = c.Email,
                    CityName = c.CityName,
                    StateAbr = c.StateAbr,
                })
                .ToList();
        }));

    public Task<CustomerProfile?> GetCustomerAsync(long customerId, CancellationToken cancellationToken) =>
        Task.FromResult(store.Read(data => data.Customers.FirstOrDefault(c => c.CustomerId == customerId)));

    public Task<IReadOnlyList<ProductOption>> SearchProductsAsync(string query, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ProductOption>>(JsonSearch.Products(store, query));

    public Task<long> CreateCustomerAsync(CustomerDraft draft, CancellationToken cancellationToken) =>
        Task.FromResult(store.Mutate(data => LedgerOps.CreateCustomer(data, draft)));

    public Task SaveCustomerAsync(CustomerProfile profile, CancellationToken cancellationToken)
    {
        store.Mutate(data => LedgerOps.SaveCustomer(data, profile));
        return Task.CompletedTask;
    }

    public Task<long> CreateInvoiceAsync(InvoiceDraft draft, CancellationToken cancellationToken) =>
        Task.FromResult(store.Mutate(data => LedgerOps.CreateInvoice(data, draft)));

    private static bool Contains(string? text, string q) =>
        text?.Contains(q, StringComparison.OrdinalIgnoreCase) == true;
}

public sealed class JsonSalesByDateRepository(JsonContextStore store) : ISalesByDateRepository
{
    public Task<IReadOnlyList<SalesByDateRow>> GetAsync(DateOnly start, DateOnly end, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SalesByDateRow>>(store.Read(data => LedgerOps.SalesByDate(data, start, end)));
}

public sealed class JsonAcquisitionsByDateRepository(JsonContextStore store) : IAcquisitionsByDateRepository
{
    public Task<IReadOnlyList<AcquisitionByDateRow>> GetAsync(DateOnly start, DateOnly end, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AcquisitionByDateRow>>(store.Read(data => LedgerOps.AcquisitionsByDate(data, start, end)));
}

internal static class JsonSearch
{
    public static List<ProductOption> Products(JsonContextStore store, string query) =>
        store.Read(data =>
        {
            var q = (query ?? "").Trim();
            return data.Products
                .Where(p => q.Length == 0
                    || p.ProductId.ToString() == q
                    || p.ProductName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || (p.ModelName?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false))
                .OrderBy(p => p.ProductName, StringComparer.OrdinalIgnoreCase)
                .Take(25)
                .Select(p => new ProductOption { ProductId = p.ProductId, ProductName = p.ProductName })
                .ToList();
        });
}
