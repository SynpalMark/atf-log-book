using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages.Sales;

public class CustomerModel : PageModel
{
    private readonly ISalesRepository _sales;

    public CustomerModel(ISalesRepository sales)
    {
        _sales = sales;
    }

    [BindProperty]
    public string FirstName { get; set; } = "";

    [BindProperty]
    public string LastName { get; set; } = "";

    [BindProperty]
    public int CustomerTypeId { get; set; } = 1;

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

    public IReadOnlyList<CustomerTypeOption> Types { get; private set; } = [];
    public string? ErrorMessage { get; private set; }
    public string? Message { get; private set; }
    public long? CreatedId { get; private set; }

    public async Task OnGetAsync(long? created, CancellationToken cancellationToken)
    {
        CreatedId = created;
        Message = TempData["Message"] as string;
        Types = await _sales.GetCustomerTypesAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Types = await _sales.GetCustomerTypesAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName))
        {
            ErrorMessage = "Enter a first and last name.";
            return Page();
        }

        try
        {
            var id = await _sales.CreateCustomerAsync(new CustomerDraft
            {
                FirstName = FirstName.Trim(),
                LastName = LastName.Trim(),
                CustomerTypeId = CustomerTypeId,
                Email = Blank(Email),
                Phone = Blank(Phone),
                Street01 = Blank(Street01),
                Street02 = Blank(Street02),
                CityName = Blank(CityName),
                StateAbr = Blank(StateAbr)?.ToUpperInvariant(),
                ZipCode5 = Blank(ZipCode5),
            }, cancellationToken);
            TempData["Message"] = $"Customer {id} was created.";
            return RedirectToPage(new { created = id });
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            return Page();
        }
    }

    private static string? Blank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
