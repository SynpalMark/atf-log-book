using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages.Reports;

public class SalesByDateRangeModel : PageModel
{
    private readonly ISalesByDateRepository _sales;

    public SalesByDateRangeModel(ISalesByDateRepository sales)
    {
        _sales = sales;
    }

    [BindProperty(SupportsGet = true)]
    public DateOnly Start { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly End { get; set; }

    public IReadOnlyList<SalesByDateRow> Lines { get; private set; } = [];

    public string? ErrorMessage { get; private set; }

    public int InvoiceCount => Lines.Count;

    public int LineCount => Lines.Sum(line => line.DetailJson.Count);

    public decimal AmountTotal => Lines.Sum(line => line.InvoiceTotalAmount ?? 0);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (Start == default) Start = new DateOnly(today.Year - 1, 1, 1);
        if (End == default) End = today;

        if (End < Start)
        {
            ErrorMessage = "The end date has to be on or after the start date.";
            return;
        }

        try
        {
            Lines = await _sales.GetAsync(Start, End, cancellationToken);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public async Task<IActionResult> OnGetDownloadAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (Start == default) Start = new DateOnly(today.Year - 1, 1, 1);
        if (End == default) End = today;
        if (End < Start) return BadRequest("The end date has to be on or after the start date.");

        var lines = await _sales.GetAsync(Start, End, cancellationToken);
        var bytes = ReportCsv.Sales(lines);
        return File(bytes, "text/csv", $"Sales-{Start:yyyy-MM-dd}-to-{End:yyyy-MM-dd}.csv");
    }
}
