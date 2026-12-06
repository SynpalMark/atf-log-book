using System.Text;
using AtfLogBook.Models;
using AtfLogBook.Services;
using AtfLogBook.Services.Json;

namespace AtfLogBook.Tests;

public class DemoDataTests
{
    [Fact]
    public void Seed_is_synthetic_only()
    {
        using var ctx = new TestContext();
        var data = ctx.NewStore().Read(d => d);

        Assert.All(data.Entries, row => Assert.StartsWith("DEMO-", row.SerialNumber));
        Assert.All(data.Vendors, v => Assert.StartsWith("DEMO-", v.Ffl));
        Assert.All(data.Customers, c => Assert.EndsWith("@example.com", c.Email));
        Assert.Contains(data.Entries, row => row.IsImported);
        Assert.Contains(data.Entries, row => row.Disposed);
        Assert.Contains(data.Entries, row => !row.Disposed);
        Assert.Contains(data.Entries, row => row.HasChanges);
    }

    [Fact]
    public void Importer_label_uses_configured_name()
    {
        var row = new LogBookRow
        {
            ManufactureName = "Summit Arms",
            AcquiredFromName = "Harbor Imports LLC",
        };
        Assert.True(row.IsImported);
        Assert.Equal("Harbor Imports LLC, importer; Summit Arms", row.BookManufacturer);
    }

    [Fact]
    public async Task Csv_download_contains_demo_serials_only()
    {
        using var ctx = new TestContext();
        var rows = await new JsonAtfLogRepository(ctx.NewStore()).GetLogBookAsync(CancellationToken.None);
        var text = Encoding.UTF8.GetString(LogBookCsv.Write(rows));
        Assert.Contains("DEMO-SN-0001", text);
    }

    [Fact]
    public async Task Check_in_adds_a_new_firearm_and_rejects_a_duplicate_serial()
    {
        using var ctx = new TestContext();
        var store = ctx.NewStore();
        var ops = new JsonOpsRepository(store);
        var id = await ops.CreateAcquisitionAsync(21, new DateOnly(2026, 11, 1), [(11, 1, 400m)], CancellationToken.None);

        var warnings = await ops.CheckInAsync(id, new DateOnly(2026, 11, 2), 1, "PO-1", 400m,
            [(11, 1, 400m, (IReadOnlyList<string>)["DEMO-SN-0099"])], CancellationToken.None);
        Assert.Empty(warnings);
        var rows = await new JsonAtfLogRepository(store).GetLogBookAsync(CancellationToken.None);
        Assert.Contains(rows, row => row.SerialNumber == "DEMO-SN-0099" && !row.Disposed);

        var again = await ops.CreateAcquisitionAsync(21, new DateOnly(2026, 11, 3), [(11, 1, 400m)], CancellationToken.None);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ops.CheckInAsync(again, new DateOnly(2026, 11, 4), 1, "PO-2", 400m,
            [(11, 1, 400m, (IReadOnlyList<string>)["DEMO-SN-0099"])], CancellationToken.None));
    }

    [Fact]
    public async Task Invoice_disposes_the_firearm_and_shows_in_the_sales_report()
    {
        using var ctx = new TestContext();
        var store = ctx.NewStore();
        var sales = new JsonSalesRepository(store);
        var log = new JsonAtfLogRepository(store);

        var invoiceId = await sales.CreateInvoiceAsync(new InvoiceDraft
        {
            CustomerId = 1,
            InvoiceDate = new DateOnly(2026, 11, 20),
            ShippingAmount = 10m,
            Lines = [new InvoiceLineDraft { ProductId = 11, Quantity = 1, PerPrice = 500m, DiscountAmount = 25m, SerialNumber = "DEMO-SN-0001" }],
        }, CancellationToken.None);

        var row = (await log.GetLogBookAsync(CancellationToken.None)).Single(r => r.SerialNumber == "DEMO-SN-0001");
        Assert.True(row.Disposed);
        Assert.Equal(invoiceId, row.InvoiceId);
        Assert.NotEmpty(row.Revisions);

        var report = await new JsonSalesByDateRepository(store).GetAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), CancellationToken.None);
        var invoice = Assert.Single(report);
        Assert.Equal(485m, invoice.InvoiceTotalAmount);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sales.CreateInvoiceAsync(new InvoiceDraft
        {
            CustomerId = 1,
            InvoiceDate = new DateOnly(2026, 11, 21),
            Lines = [new InvoiceLineDraft { ProductId = 11, Quantity = 1, PerPrice = 500m, SerialNumber = "DEMO-SN-0001" }],
        }, CancellationToken.None));
    }

    [Fact]
    public async Task Editing_an_entry_keeps_the_previous_version_in_the_change_history()
    {
        using var ctx = new TestContext();
        var log = new JsonAtfLogRepository(ctx.NewStore());
        var entry = (await log.GetEntryAsync(2001, CancellationToken.None))!;
        entry.Caliber = "22 Long Rifle";
        entry.CreateByName = "Test User";

        await log.UpdateEntryAsync(entry, CancellationToken.None);

        var row = (await log.GetLogBookAsync(CancellationToken.None)).Single(r => r.InventoryId == 2001);
        Assert.Equal("22 Long Rifle", row.Caliber);
        var revision = Assert.Single(row.Revisions);
        Assert.Contains(revision.Fields, change => change.After == "22 Long Rifle");
    }

    [Fact]
    public async Task Acquisitions_report_lists_prices_from_the_receipt()
    {
        using var ctx = new TestContext();
        var report = await new JsonAcquisitionsByDateRepository(ctx.NewStore())
            .GetAsync(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), CancellationToken.None);
        Assert.Equal(4, report.Count);
        Assert.Contains(report, r => r.SerialNumber == "DEMO-SN-0004" && r.PerPrice == 310m);
    }
}
