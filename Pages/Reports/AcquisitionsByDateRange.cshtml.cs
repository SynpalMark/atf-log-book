using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages.Reports;

public class AcquisitionsByDateRangeModel : PageModel
{
    private readonly IAcquisitionsByDateRepository _acquisitions;

    public AcquisitionsByDateRangeModel(IAcquisitionsByDateRepository acquisitions)
    {
        _acquisitions = acquisitions;
    }

    [BindProperty(SupportsGet = true)]
    public DateOnly Start { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly End { get; set; }

    public IReadOnlyList<AcquisitionByDateRow> Lines { get; private set; } = [];

    public string? ErrorMessage { get; private set; }

    public IEnumerable<AcquisitionByDateRow> Firearms => Lines.Where(line => line.IsFirearm);

    public int FirearmCount => Firearms.Count();

    public decimal CostTotal => Firearms.Sum(line => line.PerPrice ?? 0);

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
            Lines = await _acquisitions.GetAsync(Start, End, cancellationToken);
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

        var lines = await _acquisitions.GetAsync(Start, End, cancellationToken);
        var bytes = ReportCsv.Acquisitions(lines.Where(line => line.IsFirearm));
        return File(bytes, "text/csv", $"Acquisitions-{Start:yyyy-MM-dd}-to-{End:yyyy-MM-dd}.csv");
    }
}
