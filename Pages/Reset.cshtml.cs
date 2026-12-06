using AtfLogBook.Services.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages;

public class ResetModel : PageModel
{
    private readonly JsonContextStore _store;

    public ResetModel(JsonContextStore store)
    {
        _store = store;
    }

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        _store.Reset();
        TempData["Message"] = "Demo data was reset to the sample data.";
        return RedirectToPage("/Index");
    }
}
