using System.Text;
using AtfLogBook.Models;

namespace AtfLogBook.Services;

public static class LogBookCsv
{
    public static byte[] Write(IReadOnlyList<LogBookRow> lines)
    {
        var csv = new StringBuilder();
        csv.Append('\uFEFF');
        csv.AppendLine(string.Join(",",
            "Manufacturer",
            "Model",
            "Serial Number",
            "Type",
            "Caliber or Gauge",
            "Date Received",
            "Received From",
            "Received From FFL",
            "Date of Disposition",
            "Disposed To",
            "Disposed To Address",
            "Disposition FFL",
            "Invoice Number"));

        foreach (var line in lines)
        {
            csv.Append(Cell(line.BookManufacturer)).Append(',');
            csv.Append(Cell(line.BookModel)).Append(',');
            csv.Append(Cell(line.SerialNumber)).Append(',');
            csv.Append(Cell(string.IsNullOrWhiteSpace(line.TypeCode) ? "" : line.TypeLabel)).Append(',');
            csv.Append(Cell(line.Caliber)).Append(',');
            csv.Append(Cell(LogBookRow.BookDate(line.AcquireDate, blank: true))).Append(',');
            csv.Append(Cell(line.AcquiredFromName)).Append(',');
            csv.Append(Cell(line.AcquiredFromFFL)).Append(',');
            csv.Append(Cell(line.HasTransfer ? LogBookRow.BookDate(line.InvoiceDate, blank: true) : "")).Append(',');
            csv.Append(Cell(line.HasTransfer ? line.Transferee : "")).Append(',');
            csv.Append(Cell(line.HasTransfer ? line.CustomerAddress : "")).Append(',');
            csv.Append(Cell(line.HasTransfer ? line.FflNumber : "")).Append(',');
            csv.Append(Cell(line.HasTransfer ? line.InvoiceNumber : ""));
            csv.AppendLine();
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    private static string Cell(string? value)
    {
        var text = value ?? "";
        if (text is "—") text = "";
        if (text.Contains('"') || text.Contains(',') || text.Contains('\n') || text.Contains('\r'))
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        return text;
    }
}
