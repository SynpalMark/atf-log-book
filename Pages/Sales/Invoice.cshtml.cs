using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages.Sales;

public class InvoiceModel : PageModel
{
    private readonly ISalesRepository _sales;

    public InvoiceModel(ISalesRepository sales)
    {
        _sales = sales;
    }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    [BindProperty(SupportsGet = true)]
    public long? CustomerId { get; set; }

    [BindProperty]
    public DateOnly InvoiceDate { get; set; }

    [BindProperty]
    public string? PoNumber { get; set; }

    [BindProperty]
    public decimal ShippingAmount { get; set; }

    [BindProperty]
    public string? FflDealerName { get; set; }

    [BindProperty]
    public string? FflNumber { get; set; }

    [BindProperty]
    public List<InvoiceLineInput> Lines { get; set; } = [];

    public IReadOnlyList<ProductOption> Matches { get; private set; } = [];
    public string? CustomerName { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string? Message { get; private set; }
    public long? CreatedId { get; private set; }

    public async Task OnGetAsync(long? created, CancellationToken cancellationToken)
    {
        CreatedId = created;
        Message = TempData["Message"] as string;
        if (InvoiceDate == default) InvoiceDate = DateOnly.FromDateTime(DateTime.Today);
        if (Lines.Count == 0)
            Lines = [new InvoiceLineInput(), new InvoiceLineInput(), new InvoiceLineInput()];
        await LoadAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        var lines = Lines
            .Where(line => line.ProductId > 0 && line.Quantity > 0)
            .ToList();
        if (CustomerId is null or <= 0)
        {
            ErrorMessage = "Enter a customer id.";
            return Page();
        }

        if (lines.Count == 0)
        {
            ErrorMessage = "Add at least one product.";
            return Page();
        }

        foreach (var line in lines)
        {
            if (line.DiscountAmount < 0)
            {
                ErrorMessage = "A line discount cannot be negative.";
                return Page();
            }

            if (line.DiscountAmount > line.Quantity * line.PerPrice)
            {
                ErrorMessage = $"The discount on product {line.ProductId} is larger than the line.";
                return Page();
            }
        }

        try
        {
            var id = await _sales.CreateInvoiceAsync(new InvoiceDraft
            {
                CustomerId = CustomerId.Value,
                InvoiceDate = InvoiceDate,
                PoNumber = Blank(PoNumber),
                ShippingAmount = ShippingAmount,
                FflDealerName = Blank(FflDealerName),
                FflNumber = Blank(FflNumber),
                Lines = lines.Select(line => new InvoiceLineDraft
                {
                    ProductId = line.ProductId,
                    Quantity = line.Quantity,
                    PerPrice = line.PerPrice,
                    DiscountAmount = line.DiscountAmount,
                    SerialNumber = Blank(line.SerialNumber),
                }).ToList(),
            }, cancellationToken);
            TempData["Message"] = $"Invoice {id} was created.";
            return RedirectToPage(new { created = id, CustomerId });
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            return Page();
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(Q))
            Matches = await _sales.SearchProductsAsync(Q, cancellationToken);
        if (CustomerId is > 0)
        {
            var customer = await _sales.GetCustomerAsync(CustomerId.Value, cancellationToken);
            CustomerName = customer?.CustomerName;
        }
    }

    private static string? Blank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class InvoiceLineInput
{
    public long ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal PerPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? SerialNumber { get; set; }
}
