using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages.Ops;

public class CheckInModel : PageModel
{
    private readonly IOpsRepository _ops;

    public CheckInModel(IOpsRepository ops)
    {
        _ops = ops;
    }

    [BindProperty(SupportsGet = true)]
    public long? AcquisitionId { get; set; }

    [BindProperty]
    public DateOnly ReceiveDate { get; set; }

    [BindProperty]
    public int LocationId { get; set; }

    [BindProperty]
    public string InvoiceNumber { get; set; } = "";

    [BindProperty]
    public decimal InvoiceAmount { get; set; }

    [BindProperty]
    public List<CheckInLine> Lines { get; set; } = [];

    public IReadOnlyList<AcquisitionOption> Acquisitions { get; private set; } = [];
    public IReadOnlyList<LocationOption> Locations { get; private set; } = [];
    public IReadOnlyList<AcquisitionDetailLine> Details { get; private set; } = [];
    public string? ErrorMessage { get; private set; }
    public string? Message { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Message = TempData["Message"] as string;
        await LoadAsync(cancellationToken);
        if (ReceiveDate == default) ReceiveDate = DateOnly.FromDateTime(DateTime.Today);
        if (LocationId == 0 && Locations.Count > 0)
            LocationId = Locations[0].LocationId;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (AcquisitionId is null or <= 0)
        {
            ErrorMessage = "Choose an acquisition.";
            return Page();
        }

        var received = Lines.Where(line => line.Quantity > 0).ToList();
        if (received.Count == 0)
        {
            ErrorMessage = "Enter a quantity for at least one firearm.";
            return Page();
        }

        var payload = new List<(long ProductId, int Quantity, decimal PerPrice, IReadOnlyList<string> Serials)>();
        foreach (var line in received)
        {
            var serials = SplitSerials(line.Serials);
            if (serials.Count != line.Quantity)
            {
                ErrorMessage = $"Product {line.ProductId} needs {line.Quantity} serial number{(line.Quantity == 1 ? "" : "s")}, one per firearm.";
                return Page();
            }

            if (serials.Distinct(StringComparer.OrdinalIgnoreCase).Count() != serials.Count)
            {
                ErrorMessage = $"Product {line.ProductId} has a repeated serial number.";
                return Page();
            }

            payload.Add((line.ProductId, line.Quantity, line.PerPrice, serials));
        }

        var allSerials = payload.SelectMany(line => line.Serials).ToList();
        if (allSerials.Distinct(StringComparer.OrdinalIgnoreCase).Count() != allSerials.Count)
        {
            ErrorMessage = "The same serial number is listed on more than one line.";
            return Page();
        }

        if (string.IsNullOrWhiteSpace(InvoiceNumber))
        {
            ErrorMessage = "Enter the vendor invoice number.";
            return Page();
        }

        try
        {
            var warnings = await _ops.CheckInAsync(
                AcquisitionId.Value,
                ReceiveDate,
                LocationId,
                InvoiceNumber.Trim(),
                InvoiceAmount,
                payload,
                cancellationToken);
            TempData["Message"] = warnings.Count == 0
                ? $"Checked in {allSerials.Count} firearm{(allSerials.Count == 1 ? "" : "s")} on acquisition {AcquisitionId}."
                : $"Checked in acquisition {AcquisitionId}. {string.Join(" ", warnings)}";
            return RedirectToPage(new { AcquisitionId });
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            return Page();
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Acquisitions = await _ops.GetRecentAcquisitionsAsync(cancellationToken);
        Locations = await _ops.GetLocationsAsync(cancellationToken);
        if (AcquisitionId is > 0)
            Details = await _ops.GetAcquisitionDetailsAsync(AcquisitionId.Value, cancellationToken);
    }

    private static List<string> SplitSerials(string? text) =>
        (text ?? "")
            .Split(['\r', '\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(serial => serial.Length > 0)
            .ToList();
}

public sealed class CheckInLine
{
    public long ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal PerPrice { get; set; }
    public string? Serials { get; set; }
}
