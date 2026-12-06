namespace AtfLogBook.Models;

/// <summary>
/// One firearm from ATF.Web_LogBookGet. Property names match the JSON.
/// </summary>
public sealed class LogBookRow
{
    public long InventoryId { get; set; }
    public long ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string? ManufactureName { get; set; }
    public string? Caliber { get; set; }
    public string? TypeCode { get; set; }
    public string? ModelName { get; set; }
    public string SerialNumber { get; set; } = "";
    public string StatusName { get; set; } = "";
    public long AcquisitionId { get; set; }
    public string? ApprovalDate { get; set; }
    public long AcquisitionDetailId { get; set; }
    public long ReceiveId { get; set; }
    public long ReceiveDetailId { get; set; }
    public int? InvLocBoxNumber { get; set; }
    public long? InvoiceDetailId { get; set; }
    public long? VendorId { get; set; }
    public string? AcquiredFromName { get; set; }
    public string? AcquiredFromFFL { get; set; }
    public string? AcquireDate { get; set; }
    public long? InvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? InvoiceDate { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerAddress { get; set; }
    public int? CustomerTypeId { get; set; }
    public string? FflDealerName { get; set; }
    public string? FflNumber { get; set; }
    public string? CreateByName { get; set; }
    public string? BookComment { get; set; }
    public int PageNumber { get; set; }
    public int LineNumber { get; set; }
    public string? DataTo { get; set; }
    public List<LogBookRow>? LogChangesJson { get; set; }

    public string RowKey { get; set; } = "";

    public bool HasChanges => LogChangesJson is { Count: > 0 };

    public bool Disposed =>
        StatusName.Trim().Equals("DONE", StringComparison.OrdinalIgnoreCase);

    public bool HasTransfer =>
        Disposed
        || InvoiceId is not null
        || !string.IsNullOrWhiteSpace(InvoiceNumber)
        || !string.IsNullOrWhiteSpace(InvoiceDate)
        || !string.IsNullOrWhiteSpace(CustomerName)
        || !string.IsNullOrWhiteSpace(CustomerAddress)
        || !string.IsNullOrWhiteSpace(FflDealerName)
        || !string.IsNullOrWhiteSpace(FflNumber);

    public string Transferee =>
        string.IsNullOrWhiteSpace(FflDealerName) ? CustomerName ?? "" : FflDealerName;

    public string ReceiptFrom
    {
        get
        {
            var name = (AcquiredFromName ?? "").Trim();
            var license = (AcquiredFromFFL ?? "").Trim();
            if (license.Length == 0) return name;
            if (name.Length == 0) return license;
            return $"{name}, {license}";
        }
    }

    public string DispositionReference
    {
        get
        {
            if (!HasTransfer) return "";
            if (!string.IsNullOrWhiteSpace(FflNumber)) return FflNumber.Trim();
            return (CustomerAddress ?? "").Trim();
        }
    }

    public string Stamp => StatusName switch
    {
        "In-Stock" => "In stock",
        "DONE" => "Disposed",
        "" => "—",
        _ => Disposed ? "Disposed" : StatusName,
    };

    /// <summary>Configured importer name (appsettings ImporterName). Used only for the bound-book label.</summary>
    public static string ImporterName { get; set; } = "Harbor Imports LLC";

    public bool IsImported =>
        !string.IsNullOrWhiteSpace(ImporterName)
        && (AcquiredFromName ?? "").Contains(ImporterName, StringComparison.OrdinalIgnoreCase);

    public string BookManufacturer
    {
        get
        {
            var maker = (ManufactureName ?? "").Trim();
            if (!IsImported)
                return maker;
            return maker.Length == 0
                ? $"{ImporterName}, importer"
                : $"{ImporterName}, importer; {maker}";
        }
    }

    public string TypeLabel =>
        string.IsNullOrWhiteSpace(TypeCode)
            ? "—"
            : char.ToUpperInvariant(TypeCode[0]) + TypeCode[1..].ToLowerInvariant();

    public string SearchText
    {
        get
        {
            var raw = string.Join(
                ' ',
                SerialNumber,
                ProductName,
                ManufactureName,
                ModelName,
                Caliber,
                TypeCode,
                AcquiredFromName,
                AcquiredFromFFL,
                AcquireDate,
                BookDate(AcquireDate, blank: true),
                CustomerName,
                CustomerAddress,
                FflDealerName,
                FflNumber,
                InvoiceId?.ToString(),
                InvoiceNumber,
                StatusName);
            return new string(raw.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        }
    }

    public string BookModel =>
        string.IsNullOrWhiteSpace(ModelName) ? ProductName : ModelName;

    public static string BookDate(string? iso, bool blank)
    {
        var formatted = BookDate(iso);
        return blank && formatted == "—" ? "" : formatted;
    }

    public static string BookDate(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso) || iso.Length < 10 || iso[4] != '-' || iso[7] != '-')
            return string.IsNullOrWhiteSpace(iso) ? "—" : iso;
        return $"{iso[5..7]}/{iso[8..10]}/{iso[..4]}";
    }

    public static string Show(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "—" : value;

    public static string Show(long? value) =>
        value?.ToString() ?? "—";

    public static string Show(int? value) =>
        value?.ToString() ?? "—";

    public IReadOnlyList<LogRevision> Revisions
    {
        get
        {
            if (!HasChanges) return [];
            var revisions = new List<LogRevision>();
            var newer = this;
            for (var i = 0; i < LogChangesJson!.Count; i++)
            {
                var older = LogChangesJson[i];
                revisions.Add(new LogRevision(i + 1, older.CreateByName, older.DataTo, Diff(newer, older)));
                newer = older;
            }

            return revisions;
        }
    }

    private static IReadOnlyList<FieldChange> Diff(LogBookRow after, LogBookRow before)
    {
        var changes = new List<FieldChange>();
        Compare(changes, "Manufacturer", before.ManufactureName, after.ManufactureName);
        Compare(changes, "Model", before.BookModel, after.BookModel);
        Compare(changes, "Product", before.ProductName, after.ProductName);
        Compare(changes, "Serial number", before.SerialNumber, after.SerialNumber);
        Compare(changes, "Type", before.TypeCode, after.TypeCode);
        Compare(changes, "Caliber", before.Caliber, after.Caliber);
        Compare(changes, "Status", before.StatusName, after.StatusName);
        Compare(changes, "Box", before.InvLocBoxNumber?.ToString(), after.InvLocBoxNumber?.ToString());
        Compare(changes, "Acquire date", BookDate(before.AcquireDate, blank: true), BookDate(after.AcquireDate, blank: true));
        Compare(changes, "Acquired from", before.AcquiredFromName, after.AcquiredFromName);
        Compare(changes, "Acquired-from FFL", before.AcquiredFromFFL, after.AcquiredFromFFL);
        Compare(changes, "Invoice date", BookDate(before.InvoiceDate, blank: true), BookDate(after.InvoiceDate, blank: true));
        Compare(changes, "Customer", before.CustomerName, after.CustomerName);
        Compare(changes, "Customer address", before.CustomerAddress, after.CustomerAddress);
        Compare(changes, "FFL dealer", before.FflDealerName, after.FflDealerName);
        Compare(changes, "Disposition FFL", before.FflNumber, after.FflNumber);
        return changes;
    }

    private static void Compare(List<FieldChange> changes, string label, string? before, string? after)
    {
        var from = before?.Trim() ?? "";
        var to = after?.Trim() ?? "";
        if (!string.Equals(from, to, StringComparison.Ordinal))
            changes.Add(new FieldChange(label, from, to));
    }
}

public sealed record LogRevision(int Number, string? RecordedBy, string? DataTo, IReadOnlyList<FieldChange> Fields)
{
    public string ChangedOn
    {
        get
        {
            if (string.IsNullOrWhiteSpace(DataTo)) return "";
            return DateTime.TryParse(DataTo, out var when)
                ? when.ToString("MM/dd/yyyy h:mm tt")
                : LogBookRow.BookDate(DataTo, blank: true);
        }
    }
}

public readonly record struct FieldChange(string Label, string Before, string After);
