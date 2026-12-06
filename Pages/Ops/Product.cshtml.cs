using AtfLogBook.Models;
using AtfLogBook.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AtfLogBook.Pages.Ops;

public class ProductModel : PageModel
{
    private readonly IOpsRepository _ops;

    public ProductModel(IOpsRepository ops)
    {
        _ops = ops;
    }

    [BindProperty]
    public decimal ProductNumber { get; set; }

    [BindProperty]
    public string ProductPack { get; set; } = "EA";

    [BindProperty]
    public string ProductName { get; set; } = "";

    [BindProperty]
    public string ProductDescription { get; set; } = "";

    [BindProperty]
    public long? ParentProductId { get; set; }

    [BindProperty]
    public int ParentProductQty { get; set; } = 1;

    [BindProperty]
    public bool IsWeb { get; set; }

    [BindProperty]
    public int Quantity { get; set; } = 1;

    [BindProperty]
    public string QuantityName { get; set; } = "Each";

    [BindProperty]
    public long ManufactureId { get; set; }

    [BindProperty]
    public string? ModelName { get; set; }

    [BindProperty]
    public string? TypeCode { get; set; }

    [BindProperty]
    public string? Caliber { get; set; }

    public IReadOnlyList<ManufacturerOption> Manufacturers { get; private set; } = [];
    public string? ErrorMessage { get; private set; }
    public string? Message { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Message = TempData["Message"] as string;
        Manufacturers = await _ops.GetManufacturersAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Manufacturers = await _ops.GetManufacturersAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(ProductName))
        {
            ErrorMessage = "Enter a product name.";
            return Page();
        }

        if (ManufactureId <= 0)
        {
            ErrorMessage = "Choose a manufacturer.";
            return Page();
        }

        try
        {
            var id = await _ops.AddProductAsync(new ProductDraft
            {
                ProductNumber = ProductNumber,
                ProductPack = string.IsNullOrWhiteSpace(ProductPack) ? "EA" : ProductPack.Trim(),
                ProductName = ProductName.Trim(),
                ProductDescription = string.IsNullOrWhiteSpace(ProductDescription) ? ProductName.Trim() : ProductDescription.Trim(),
                ParentProductId = ParentProductId,
                ParentProductQty = ParentProductQty <= 0 ? 1 : ParentProductQty,
                IsWeb = IsWeb,
                Quantity = Quantity <= 0 ? 1 : Quantity,
                QuantityName = string.IsNullOrWhiteSpace(QuantityName) ? "Each" : QuantityName.Trim(),
                ManufactureId = ManufactureId,
                ModelName = Blank(ModelName),
                TypeCode = Blank(TypeCode),
                Caliber = Blank(Caliber),
            }, cancellationToken);
            TempData["Message"] = $"Product {id} was added.";
            return RedirectToPage();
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
