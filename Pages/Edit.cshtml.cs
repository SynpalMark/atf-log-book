using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages;

public class EditModel : PageModel
{
    private readonly IAtfLogRepository _log;

    public EditModel(IAtfLogRepository log)
    {
        _log = log;
    }

    [BindProperty(SupportsGet = true)]
    public long InventoryId { get; set; }

    [BindProperty]
    public LogBookEntry Entry { get; set; } = new();

    public string? ErrorMessage { get; private set; }
    public string? Message { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Message = TempData["Message"] as string;
        var entry = await LoadAsync(cancellationToken);
        if (entry is null)
        {
            ErrorMessage = "That log book entry was not found.";
            return Page();
        }

        Entry = entry;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Entry.InventoryId = InventoryId;
        if (string.IsNullOrWhiteSpace(Entry.ManufactureName)
            || string.IsNullOrWhiteSpace(Entry.ModelName)
            || string.IsNullOrWhiteSpace(Entry.ProductName)
            || string.IsNullOrWhiteSpace(Entry.TypeCode)
            || string.IsNullOrWhiteSpace(Entry.StatusName))
        {
            ErrorMessage = "Manufacturer, model, product, type, and status are required.";
            return Page();
        }

        if (string.IsNullOrWhiteSpace(Entry.CreateByName))
        {
            ErrorMessage = "Enter your name so the change is recorded.";
            return Page();
        }

        Entry.CreateByName = Entry.CreateByName.Trim();
        try
        {
            await _log.UpdateEntryAsync(Entry, cancellationToken);
            TempData["Message"] = $"Saved inventory {InventoryId}. The previous version is in the change history.";
            return RedirectToPage(new { InventoryId });
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            return Page();
        }
    }

    private Task<LogBookEntry?> LoadAsync(CancellationToken cancellationToken) =>
        InventoryId <= 0 ? Task.FromResult<LogBookEntry?>(null) : _log.GetEntryAsync(InventoryId, cancellationToken);
}
