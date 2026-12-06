using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages;

public class IndexModel : PageModel
{
    private readonly IAtfLogRepository _log;

    public IndexModel(IAtfLogRepository log)
    {
        _log = log;
    }

    public IReadOnlyList<LogBookRow> Lines { get; private set; } = [];

    public string? ErrorMessage { get; private set; }

    public string? Message { get; private set; }

    public int InStockCount => Lines.Count(line => !line.Disposed);

    public int DisposedCount => Lines.Count - InStockCount;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Message = TempData["Message"] as string;
        try
        {
            Lines = await _log.GetLogBookAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public async Task<IActionResult> OnGetDownloadAsync(CancellationToken cancellationToken)
    {
        var lines = await _log.GetLogBookAsync(cancellationToken);
        var bytes = LogBookCsv.Write(lines);
        return File(bytes, "text/csv", $"ATF-Log-Book-{DateTime.Today:yyyy-MM-dd}.csv");
    }
}