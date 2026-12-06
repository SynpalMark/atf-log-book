using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages;

public class PrintModel : PageModel
{
    private readonly IAtfLogRepository _log;

    public PrintModel(IAtfLogRepository log, IConfiguration configuration)
    {
        _log = log;
        DealerName = configuration["DealerName"] ?? "";
        DealerFfl = configuration["DealerFfl"] ?? "";
    }

    public IReadOnlyList<LogBookRow> Lines { get; private set; } = [];

    public IReadOnlyList<BookPage> Pages { get; private set; } = [];

    public string? ErrorMessage { get; private set; }

    public string DealerName { get; }

    public string DealerFfl { get; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try
        {
            Lines = await _log.GetLogBookAsync(cancellationToken);
            Pages = Lines
                .GroupBy(line => line.PageNumber)
                .OrderBy(group => group.Key)
                .Select(group => new BookPage(
                    group.Key,
                    group.OrderBy(line => line.LineNumber).ThenBy(line => line.SerialNumber).ToList()))
                .ToList();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public sealed record BookPage(int Number, IReadOnlyList<LogBookRow> Lines);
}
