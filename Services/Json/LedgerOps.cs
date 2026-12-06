using System.Globalization;
using AtfLogBook.Models;

namespace AtfLogBook.Services.Json;

/// <summary>
/// The business rules, written against the in-memory JSON document. These replace the
/// stored procedures of a database-backed version: one method per action.
/// </summary>
internal static class LedgerOps
{
    private const int LinesPerPage = 20;
    public const string DemoUser = "demo";

    // ---------- log book ----------

    public static List<LogBookRow> LogBook(DemoData data)
    {
        var rows = data.Entries
            .OrderBy(row => row.AcquireDate ?? "", StringComparer.Ordinal)
            .ThenBy(row => row.SerialNumber, StringComparer.Ordinal)
            .ToList();
        for (var i = 0; i < rows.Count; i++)
            rows[i].RowKey = $"{rows[i].InventoryId}-{i}";
        return rows;
    }

    public static LogBookEntry? GetEntry(DemoData data, long inventoryId)
    {
        var row = data.Entries.FirstOrDefault(r => r.InventoryId == inventoryId);
        return row is null ? null : ToEntry(row);
    }

    /// <summary>
    /// Saves an edit. The row as it was before the edit is pushed onto LogChangesJson
    /// (newest first). This is the demo's replacement for a database temporal table.
    /// </summary>
    public static void UpdateEntry(DemoData data, LogBookEntry entry)
    {
        var index = data.Entries.FindIndex(r => r.InventoryId == entry.InventoryId);
        if (index < 0)
            throw new InvalidOperationException($"Inventory {entry.InventoryId} was not found.");

        var current = data.Entries[index];
        var older = JsonContextStore.Clone(current);
        older.LogChangesJson = null;
        older.DataTo = DateTime.Now.ToString("s", CultureInfo.InvariantCulture);

        var updated = JsonContextStore.Clone(current);
        updated.ProductName = entry.ProductName.Trim();
        updated.ManufactureName = entry.ManufactureName.Trim();
        updated.Caliber = Blank(entry.Caliber);
        updated.TypeCode = entry.TypeCode.Trim();
        updated.ModelName = entry.ModelName.Trim();
        updated.SerialNumber = (entry.SerialNumber ?? current.SerialNumber).Trim();
        updated.StatusName = entry.StatusName.Trim();
        updated.ApprovalDate = Iso(entry.ApprovalDate);
        updated.InvLocBoxNumber = entry.InvLocBoxNumber;
        updated.AcquireDate = Iso(entry.AcquireDate);
        updated.AcquiredFromName = Blank(entry.AcquiredFromName);
        updated.AcquiredFromFFL = Blank(entry.AcquiredFromFFL);
        updated.InvoiceId = entry.InvoiceId;
        updated.InvoiceNumber = Blank(entry.InvoiceNumber);
        updated.InvoiceDate = Iso(entry.InvoiceDate);
        updated.CustomerName = Blank(entry.CustomerName);
        updated.CustomerAddress = Blank(entry.CustomerAddress);
        updated.CustomerTypeId = entry.CustomerTypeId;
        updated.FflDealerName = Blank(entry.FflDealerName);
        updated.FflNumber = Blank(entry.FflNumber);
        updated.BookComment = Blank(entry.BookComment);
        updated.CreateByName = entry.CreateByName.Trim();
        updated.DataTo = null;
        updated.LogChangesJson = [older, .. current.LogChangesJson ?? []];
        data.Entries[index] = updated;
    }

    private static LogBookEntry ToEntry(LogBookRow row) => new()
    {
        InventoryId = row.InventoryId,
        ProductId = row.ProductId,
        ProductName = row.ProductName,
        ManufactureName = row.ManufactureName ?? "",
        Caliber = row.Caliber,
        TypeCode = row.TypeCode ?? "",
        ModelName = row.ModelName ?? "",
        SerialNumber = row.SerialNumber,
        StatusName = row.StatusName,
        ApprovalDate = ParseDate(row.ApprovalDate),
        InvLocBoxNumber = row.InvLocBoxNumber,
        AcquireDate = ParseDate(row.AcquireDate),
        AcquiredFromName = row.AcquiredFromName,
        AcquiredFromFFL = row.AcquiredFromFFL,
        InvoiceId = row.InvoiceId,
        InvoiceNumber = row.InvoiceNumber,
        InvoiceDate = ParseDate(row.InvoiceDate),
        CustomerName = row.CustomerName,
        CustomerAddress = row.CustomerAddress,
        CustomerTypeId = row.CustomerTypeId,
        FflDealerName = row.FflDealerName,
        FflNumber = row.FflNumber,
        BookComment = row.BookComment,
        CreateByName = "",
    };

    // ---------- operations ----------

    public static long AddProduct(DemoData data, ProductDraft draft)
    {
        if (data.Manufacturers.All(m => m.ManufactureId != draft.ManufactureId))
            throw new InvalidOperationException("Choose a manufacturer from the list.");
        var id = data.Next.ProductId++;
        data.Products.Add(new ProductRecord
        {
            ProductId = id,
            ProductNumber = draft.ProductNumber,
            ProductPack = draft.ProductPack,
            ProductName = draft.ProductName,
            ProductDescription = draft.ProductDescription,
            ParentProductId = draft.ParentProductId,
            ParentProductQty = draft.ParentProductQty,
            IsWeb = draft.IsWeb,
            Quantity = draft.Quantity,
            QuantityName = draft.QuantityName,
            ManufactureId = draft.ManufactureId,
            ModelName = draft.ModelName,
            TypeCode = draft.TypeCode,
            Caliber = draft.Caliber,
        });
        return id;
    }

    public static long CreateAcquisition(
        DemoData data, long vendorId, DateOnly approvalDate,
        IReadOnlyList<(long ProductId, int Quantity, decimal PerPrice)> lines)
    {
        if (data.Vendors.All(v => v.VendorId != vendorId))
            throw new InvalidOperationException("Choose a vendor from the list.");
        if (lines.Count == 0)
            throw new InvalidOperationException("Add at least one product.");

        var acquisition = new AcquisitionRecord
        {
            AcquisitionId = data.Next.AcquisitionId++,
            ApprovalDate = Iso(approvalDate),
            VendorId = vendorId,
        };
        foreach (var (productId, quantity, perPrice) in lines)
        {
            if (data.Products.All(p => p.ProductId != productId))
                throw new InvalidOperationException($"Product {productId} does not exist.");
            if (quantity <= 0)
                throw new InvalidOperationException("Quantities must be greater than zero.");
            acquisition.Lines.Add(new AcquisitionLineRecord
            {
                DetailId = data.Next.AcquisitionDetailId++,
                ProductId = productId,
                Quantity = quantity,
                PerPrice = perPrice,
            });
        }

        data.Acquisitions.Add(acquisition);
        return acquisition.AcquisitionId;
    }

    public static IReadOnlyList<string> CheckIn(
        DemoData data, long acquisitionId, DateOnly receiveDate, int locationId,
        string invoiceNumber, decimal invoiceAmount,
        IReadOnlyList<(long ProductId, int Quantity, decimal PerPrice, IReadOnlyList<string> Serials)> lines)
    {
        var acquisition = data.Acquisitions.FirstOrDefault(a => a.AcquisitionId == acquisitionId)
            ?? throw new InvalidOperationException($"Acquisition {acquisitionId} was not found.");
        var vendor = data.Vendors.FirstOrDefault(v => v.VendorId == acquisition.VendorId);
        if (data.Locations.All(l => l.LocationId != locationId))
            throw new InvalidOperationException("Choose a receiving location.");

        var warnings = new List<string>();
        var knownSerials = new HashSet<string>(
            data.Entries.Select(e => e.SerialNumber), StringComparer.OrdinalIgnoreCase);
        var receipt = new ReceiptRecord
        {
            ReceiveId = data.Next.ReceiveId++,
            AcquisitionId = acquisitionId,
            ReceiveDate = Iso(receiveDate),
            LocationId = locationId,
            InvoiceNumber = invoiceNumber,
            InvoiceAmount = invoiceAmount,
        };

        foreach (var (productId, quantity, perPrice, serials) in lines)
        {
            var product = data.Products.FirstOrDefault(p => p.ProductId == productId)
                ?? throw new InvalidOperationException($"Product {productId} does not exist.");

            var ordered = acquisition.Lines.Where(l => l.ProductId == productId).Sum(l => l.Quantity);
            var alreadyReceived = data.Receipts
                .Where(r => r.AcquisitionId == acquisitionId)
                .SelectMany(r => r.Lines)
                .Where(l => l.ProductId == productId)
                .Sum(l => l.Quantity);
            if (ordered == 0)
                warnings.Add($"Product {productId} was not on acquisition {acquisitionId}.");
            else if (alreadyReceived + quantity > ordered)
                warnings.Add($"Product {productId}: {alreadyReceived + quantity} received, {ordered} ordered.");

            var detail = new ReceiptLineRecord
            {
                ReceiveDetailId = data.Next.ReceiveDetailId++,
                ProductId = productId,
                Quantity = quantity,
                PerPrice = perPrice,
            };
            receipt.Lines.Add(detail);

            var maker = data.Manufacturers.FirstOrDefault(m => m.ManufactureId == product.ManufactureId);
            var acquisitionDetail = acquisition.Lines.FirstOrDefault(l => l.ProductId == productId);
            foreach (var serial in serials)
            {
                if (!knownSerials.Add(serial))
                    throw new InvalidOperationException($"Serial number {serial} is already in the log book.");

                data.Entries.Add(new LogBookRow
                {
                    InventoryId = data.Next.InventoryId++,
                    ProductId = productId,
                    ProductName = product.ProductName,
                    ManufactureName = maker?.ManufactureName,
                    Caliber = product.Caliber,
                    TypeCode = product.TypeCode,
                    ModelName = product.ModelName,
                    SerialNumber = serial,
                    StatusName = "In-Stock",
                    AcquisitionId = acquisitionId,
                    ApprovalDate = acquisition.ApprovalDate,
                    AcquisitionDetailId = acquisitionDetail?.DetailId ?? 0,
                    ReceiveId = receipt.ReceiveId,
                    ReceiveDetailId = detail.ReceiveDetailId,
                    VendorId = acquisition.VendorId,
                    AcquiredFromName = vendor?.VendorName,
                    AcquiredFromFFL = vendor?.Ffl,
                    AcquireDate = Iso(receiveDate),
                    CreateByName = DemoUser,
                    PageNumber = (data.Entries.Count / LinesPerPage) + 1,
                    LineNumber = (data.Entries.Count % LinesPerPage) + 1,
                });
            }
        }

        var lineTotal = receipt.Lines.Sum(l => l.Quantity * l.PerPrice);
        if (Math.Abs(lineTotal - invoiceAmount) > 0.005m)
            warnings.Add($"The vendor invoice amount {invoiceAmount:C} differs from the line total {lineTotal:C}.");

        data.Receipts.Add(receipt);
        return warnings;
    }

    public static long CreateCustomer(DemoData data, CustomerDraft draft)
    {
        if (data.CustomerTypes.All(t => t.CustomerTypeId != draft.CustomerTypeId))
            throw new InvalidOperationException("Choose a customer type.");
        var profile = new CustomerProfile
        {
            CustomerId = data.Next.CustomerId++,
            FirstName = draft.FirstName.Trim(),
            LastName = draft.LastName.Trim(),
            CustomerName = $"{draft.FirstName.Trim()} {draft.LastName.Trim()}".Trim(),
            CustomerTypeId = draft.CustomerTypeId,
            Email = Blank(draft.Email),
            Phone = Blank(draft.Phone),
            Street01 = Blank(draft.Street01),
            Street02 = Blank(draft.Street02),
            CityName = Blank(draft.CityName),
            StateAbr = Blank(draft.StateAbr),
            ZipCode5 = Blank(draft.ZipCode5),
        };
        data.Customers.Add(profile);
        return profile.CustomerId;
    }

    public static void SaveCustomer(DemoData data, CustomerProfile profile)
    {
        var index = data.Customers.FindIndex(c => c.CustomerId == profile.CustomerId);
        if (index < 0)
            throw new InvalidOperationException($"Customer {profile.CustomerId} was not found.");
        data.Customers[index] = profile;
    }

    /// <summary>
    /// Creates an invoice. A line with a serial number disposes of that firearm: its log row
    /// is marked DONE and gets the invoice, customer and transfer FFL.
    /// </summary>
    public static long CreateInvoice(DemoData data, InvoiceDraft draft)
    {
        var customer = data.Customers.FirstOrDefault(c => c.CustomerId == draft.CustomerId)
            ?? throw new InvalidOperationException($"Customer {draft.CustomerId} was not found.");
        if (draft.Lines.Count == 0)
            throw new InvalidOperationException("Add at least one product.");

        var invoice = new InvoiceRecord
        {
            InvoiceId = data.Next.InvoiceId++,
            InvoiceDate = Iso(draft.InvoiceDate),
            CustomerId = customer.CustomerId,
            PoNumber = Blank(draft.PoNumber),
            ShippingAmount = draft.ShippingAmount,
            FflDealerName = Blank(draft.FflDealerName),
            FflNumber = Blank(draft.FflNumber),
        };
        invoice.InvoiceNumber = $"INV-{invoice.InvoiceId:0000}";

        foreach (var line in draft.Lines)
        {
            var product = data.Products.FirstOrDefault(p => p.ProductId == line.ProductId)
                ?? throw new InvalidOperationException($"Product {line.ProductId} does not exist.");
            var serial = Blank(line.SerialNumber);
            var record = new InvoiceLineRecord
            {
                InvoiceDetailId = data.Next.InvoiceDetailId++,
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                Quantity = line.Quantity,
                PerPrice = line.PerPrice,
                DiscountAmount = line.DiscountAmount,
                SerialNumber = serial,
            };

            if (serial is null)
            {
                if (product.IsFirearm)
                    throw new InvalidOperationException($"{product.ProductName} is a firearm. Enter its serial number.");
            }
            else
            {
                if (line.Quantity != 1)
                    throw new InvalidOperationException($"A serial number line is one firearm. Set the quantity of {serial} to 1.");
                var index = data.Entries.FindIndex(e => e.SerialNumber.Equals(serial, StringComparison.OrdinalIgnoreCase));
                if (index < 0)
                    throw new InvalidOperationException($"Serial number {serial} is not in the log book.");
                var row = data.Entries[index];
                if (row.ProductId != product.ProductId)
                    throw new InvalidOperationException($"Serial number {serial} belongs to a different product.");
                if (row.Disposed)
                    throw new InvalidOperationException($"Serial number {serial} was already disposed of.");

                var older = JsonContextStore.Clone(row);
                older.LogChangesJson = null;
                older.DataTo = DateTime.Now.ToString("s", CultureInfo.InvariantCulture);
                var disposed = JsonContextStore.Clone(row);
                disposed.StatusName = "DONE";
                disposed.InvoiceId = invoice.InvoiceId;
                disposed.InvoiceNumber = invoice.InvoiceNumber;
                disposed.InvoiceDetailId = record.InvoiceDetailId;
                disposed.InvoiceDate = invoice.InvoiceDate;
                disposed.CustomerName = customer.CustomerName;
                disposed.CustomerAddress = AddressOf(customer);
                disposed.CustomerTypeId = customer.CustomerTypeId;
                disposed.FflDealerName = invoice.FflDealerName;
                disposed.FflNumber = invoice.FflNumber;
                disposed.CreateByName = DemoUser;
                disposed.LogChangesJson = [older, .. row.LogChangesJson ?? []];
                data.Entries[index] = disposed;
                record.InventoryId = row.InventoryId;
            }

            invoice.Lines.Add(record);
        }

        data.Invoices.Add(invoice);
        return invoice.InvoiceId;
    }

    // ---------- reports ----------

    public static List<SalesByDateRow> SalesByDate(DemoData data, DateOnly start, DateOnly end) =>
        data.Invoices
            .Where(i => InRange(i.InvoiceDate, start, end))
            .OrderBy(i => i.InvoiceDate, StringComparer.Ordinal)
            .ThenBy(i => i.InvoiceId)
            .Select(i =>
            {
                var customer = data.Customers.FirstOrDefault(c => c.CustomerId == i.CustomerId);
                var discount = i.Lines.Sum(l => l.DiscountAmount);
                var total = i.Lines.Sum(l => (l.Quantity * l.PerPrice) - l.DiscountAmount) + i.ShippingAmount;
                return new SalesByDateRow
                {
                    InvoiceId = i.InvoiceId,
                    InvoiceUID = null,
                    InvoiceNumber = i.InvoiceNumber,
                    InvoiceDate = i.InvoiceDate,
                    ShippingAmount = i.ShippingAmount,
                    DiscountAmount = discount,
                    InvoiceTotalAmount = total,
                    CustomerId = i.CustomerId,
                    CustomerName = customer?.CustomerName,
                    FflDealerName = i.FflDealerName,
                    FflNumber = i.FflNumber,
                    DetailJson = i.Lines.Select(l => new SalesDetailRow
                    {
                        ProductId = l.ProductId,
                        ProductName = l.ProductName,
                        Quantity = l.Quantity,
                        PerPrice = l.PerPrice,
                        DiscountAmount = l.DiscountAmount,
                        DetailTotalAmount = (l.Quantity * l.PerPrice) - l.DiscountAmount,
                        SerialNumber = l.SerialNumber,
                        Iv = l.InventoryId is null ? [] : [new SalesInventoryJson { InventoryId = l.InventoryId }],
                    }).ToList(),
                };
            })
            .ToList();

    public static List<AcquisitionByDateRow> AcquisitionsByDate(DemoData data, DateOnly start, DateOnly end) =>
        data.Entries
            .Where(e => InRange(e.AcquireDate, start, end))
            .OrderBy(e => e.AcquireDate, StringComparer.Ordinal)
            .ThenBy(e => e.SerialNumber, StringComparer.Ordinal)
            .Select(e =>
            {
                var receipt = data.Receipts.FirstOrDefault(r => r.ReceiveId == e.ReceiveId);
                var detail = receipt?.Lines.FirstOrDefault(l => l.ReceiveDetailId == e.ReceiveDetailId);
                return new AcquisitionByDateRow
                {
                    InventoryId = e.InventoryId,
                    ReceiveId = e.ReceiveId,
                    ReceiveDetailId = e.ReceiveDetailId,
                    ProductId = e.ProductId,
                    ProductName = e.ProductName,
                    SerialNumber = e.SerialNumber,
                    Rv =
                    [
                        new AcquisitionReceiveJson
                        {
                            ReceiveDate = e.AcquireDate,
                            VendorId = e.VendorId,
                            Rd =
                            [
                                new AcquisitionReceiveDetailJson
                                {
                                    PerPrice = detail?.PerPrice,
                                    Cv = [new AcquisitionVendorJson { VendorName = e.AcquiredFromName }],
                                },
                            ],
                        },
                    ],
                };
            })
            .ToList();

    // ---------- helpers ----------

    public static string AddressOf(CustomerProfile c)
    {
        var street = string.Join(' ', new[] { c.Street01, c.Street02 }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var cityLine = string.Join(' ', new[] { c.CityName is null ? null : c.CityName + ",", c.StateAbr, c.ZipCode5 }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
        return string.Join(", ", new[] { street, cityLine }.Where(s => s.Length > 0));
    }

    private static bool InRange(string? date, DateOnly start, DateOnly end) =>
        ParseDate(date) is { } d && d >= start && d <= end;

    public static DateOnly? ParseDate(string? text) =>
        DateOnly.TryParse(text is { Length: >= 10 } ? text[..10] : text, CultureInfo.InvariantCulture, out var d) ? d : null;

    private static string? Iso(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? Blank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
