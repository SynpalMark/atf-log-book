using AtfLogBook.Models;

namespace AtfLogBook.Services;

public static class SalesAction
{
    public const string Customer = "Customer";
    public const string CustomerEdit = "CustomerEdit";
    public const string Invoice = "Invoice";
}

public interface ISalesRepository
{
    Task<IReadOnlyList<CustomerTypeOption>> GetCustomerTypesAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<CustomerOption>> SearchCustomersAsync(string query, CancellationToken cancellationToken);
    Task<CustomerProfile?> GetCustomerAsync(long customerId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductOption>> SearchProductsAsync(string query, CancellationToken cancellationToken);
    Task<long> CreateCustomerAsync(CustomerDraft draft, CancellationToken cancellationToken);
    Task SaveCustomerAsync(CustomerProfile profile, CancellationToken cancellationToken);
    Task<long> CreateInvoiceAsync(InvoiceDraft draft, CancellationToken cancellationToken);
}

public sealed class CustomerDraft
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public int CustomerTypeId { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Street01 { get; set; }
    public string? Street02 { get; set; }
    public string? CityName { get; set; }
    public string? StateAbr { get; set; }
    public string? ZipCode5 { get; set; }
}

public sealed class InvoiceDraft
{
    public long CustomerId { get; set; }
    public DateOnly InvoiceDate { get; set; }
    public string? PoNumber { get; set; }
    public decimal ShippingAmount { get; set; }
    public string? FflDealerName { get; set; }
    public string? FflNumber { get; set; }
    public IReadOnlyList<InvoiceLineDraft> Lines { get; set; } = [];
}

public sealed class InvoiceLineDraft
{
    public long ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal PerPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? SerialNumber { get; set; }
}
