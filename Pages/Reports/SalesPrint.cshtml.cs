using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages.Reports;

public class SalesPrintModel : PageModel
{
    private readonly ISalesByDateRepository _sales;

    public SalesPrintModel(ISalesByDateRepository sales)
    {
        _sales = sales;
    }

    [BindProperty(SupportsGet = true)]
    public DateOnly Start { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly End { get; set; }

    public IReadOnlyList<SalesByDateRow> Lines { get; private set; } = [];

    public string? ErrorMessage { get; private set; }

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
}
