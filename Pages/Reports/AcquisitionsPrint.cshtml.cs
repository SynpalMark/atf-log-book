using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages.Reports;

public class AcquisitionsPrintModel : PageModel
{
    private readonly IAcquisitionsByDateRepository _acquisitions;

    public AcquisitionsPrintModel(IAcquisitionsByDateRepository acquisitions)
    {
        _acquisitions = acquisitions;
    }

    [BindProperty(SupportsGet = true)]
    public DateOnly Start { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly End { get; set; }

    public IReadOnlyList<AcquisitionByDateRow> Firearms { get; private set; } = [];

    public string? ErrorMessage { get; private set; }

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
            var lines = await _acquisitions.GetAsync(Start, End, cancellationToken);
            Firearms = lines.Where(line => line.IsFirearm).ToList();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
