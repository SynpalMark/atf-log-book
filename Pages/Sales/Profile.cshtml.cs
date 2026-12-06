using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages.Sales;

public class ProfileModel : PageModel
{
    private readonly ISalesRepository _sales;

    public ProfileModel(ISalesRepository sales)
    {
        _sales = sales;
    }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    [BindProperty(SupportsGet = true)]
    public long? CustomerId { get; set; }

    [BindProperty]
    public string FirstName { get; set; } = "";

    [BindProperty]
    public string LastName { get; set; } = "";

    [BindProperty]
    public string CustomerName { get; set; } = "";

    [BindProperty]
    public string? Email { get; set; }

    [BindProperty]
    public string? Phone { get; set; }

    [BindProperty]
    public string? Street01 { get; set; }

    [BindProperty]
    public string? Street02 { get; set; }

    [BindProperty]
    public string? CityName { get; set; }

    [BindProperty]
    public string? StateAbr { get; set; }

    [BindProperty]
    public string? ZipCode5 { get; set; }

    public IReadOnlyList<AtfLogBook.Models.CustomerOption> Matches { get; private set; } = [];
    public string? ErrorMessage { get; private set; }
    public string? Message { get; private set; }
    public bool Found { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Message = TempData["Message"] as string;
        await LoadAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (CustomerId is null or <= 0)
        {
            ErrorMessage = "Choose a customer.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        if (string.IsNullOrWhiteSpace(FirstName) && string.IsNullOrWhiteSpace(LastName) && string.IsNullOrWhiteSpace(CustomerName))
        {
            ErrorMessage = "Enter a name.";
            Found = true;
            return Page();
        }

        try
        {
            await _sales.SaveCustomerAsync(new AtfLogBook.Models.CustomerProfile
            {
                CustomerId = CustomerId.Value,
                FirstName = FirstName.Trim(),
                LastName = LastName.Trim(),
                CustomerName = string.IsNullOrWhiteSpace(CustomerName)
                    ? $"{FirstName} {LastName}".Trim()
                    : CustomerName.Trim(),
                Email = Blank(Email),
                Phone = Blank(Phone),
                Street01 = Blank(Street01),
                Street02 = Blank(Street02),
                CityName = Blank(CityName),
                StateAbr = Blank(StateAbr)?.ToUpperInvariant(),
                ZipCode5 = Blank(ZipCode5),
            }, cancellationToken);
            TempData["Message"] = $"Customer {CustomerId} was saved.";
            return RedirectToPage(new { CustomerId });
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Found = true;
            return Page();
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(Q))
            Matches = await _sales.SearchCustomersAsync(Q, cancellationToken);

        if (CustomerId is not > 0) return;
        var profile = await _sales.GetCustomerAsync(CustomerId.Value, cancellationToken);
        if (profile is null)
        {
            ErrorMessage ??= "That customer was not found.";
            return;
        }

        Found = true;
        if (Request.Method == "GET")
        {
            FirstName = profile.FirstName ?? "";
            LastName = profile.LastName ?? "";
            CustomerName = profile.CustomerName;
            Email = profile.Email;
            Phone = profile.Phone;
            Street01 = profile.Street01;
            Street02 = profile.Street02;
            CityName = profile.CityName;
            StateAbr = profile.StateAbr;
            ZipCode5 = profile.ZipCode5;
        }
    }

    private static string? Blank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
