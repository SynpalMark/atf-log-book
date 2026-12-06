using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages.Ops;

public class AcquisitionModel : PageModel
{
    private readonly IOpsRepository _ops;

    public AcquisitionModel(IOpsRepository ops)
    {
        _ops = ops;
    }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    [BindProperty]
    public long VendorId { get; set; }

    [BindProperty]
    public DateOnly ApprovalDate { get; set; }

    [BindProperty]
    public List<AcquisitionLineInput> Lines { get; set; } = [];

    public IReadOnlyList<VendorOption> Vendors { get; private set; } = [];
    public IReadOnlyList<ProductOption> Matches { get; private set; } = [];
    public string? ErrorMessage { get; private set; }
    public string? Message { get; private set; }
    public long? CreatedId { get; private set; }
    [BindProperty(SupportsGet = true)]
    public long? Created { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Message = TempData["Message"] as string;
        CreatedId = Created;
        if (ApprovalDate == default) ApprovalDate = DateOnly.FromDateTime(DateTime.Today);
        if (Lines.Count == 0)
            Lines = [new AcquisitionLineInput(), new AcquisitionLineInput(), new AcquisitionLineInput()];
        await LoadAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        var lines = Lines
            .Where(line => line.ProductId > 0 && line.Quantity > 0)
            .Select(line => (line.ProductId, line.Quantity, line.PerPrice))
            .ToList();
        if (VendorId <= 0)
        {
            ErrorMessage = "Choose a vendor.";
            return Page();
        }

        if (lines.Count == 0)
        {
            ErrorMessage = "Add at least one product, quantity, and price.";
            return Page();
        }

        try
        {
            var id = await _ops.CreateAcquisitionAsync(VendorId, ApprovalDate, lines, cancellationToken);
            TempData["Message"] = $"Acquisition {id} was created with {lines.Count} detail line{(lines.Count == 1 ? "" : "s")}.";
            return RedirectToPage(new { created = id });
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            return Page();
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Vendors = await _ops.GetVendorsAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(Q))
            Matches = await _ops.SearchProductsAsync(Q, cancellationToken);
    }
}

public sealed class AcquisitionLineInput
{
    public long ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal PerPrice { get; set; }
}
