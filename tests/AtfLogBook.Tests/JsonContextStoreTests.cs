using System.Text.Json;
using AtfLogBook.Models;
using AtfLogBook.Services;
using AtfLogBook.Services.Json;

namespace AtfLogBook.Tests;

public class JsonContextStoreTests
{
    [Fact]
    public void Missing_file_is_created_from_the_seed()
    {
        using var ctx = new TestContext();
        Assert.False(File.Exists(ctx.LivePath));

        var store = ctx.NewStore();
        var count = store.Read(d => d.Entries.Count);

        Assert.True(File.Exists(ctx.LivePath));
        Assert.True(count >= 8);
        using var seedDoc = JsonDocument.Parse(File.ReadAllText(ctx.SeedPath));
        Assert.Equal(seedDoc.RootElement.GetProperty("entries").GetArrayLength(), count);
    }

    [Fact]
    public async Task Changes_round_trip_through_the_file()
    {
        using var ctx = new TestContext();
        var sales = new JsonSalesRepository(ctx.NewStore());
        var id = await sales.CreateCustomerAsync(new CustomerDraft
        {
            FirstName = "Round",
            LastName = "Trip",
            CustomerTypeId = 1,
            Email = "round.trip@example.com",
        }, CancellationToken.None);

        // A brand new store (as after an app restart) reads the same file.
        var reloaded = new JsonSalesRepository(ctx.NewStore());
        var customer = await reloaded.GetCustomerAsync(id, CancellationToken.None);
        Assert.NotNull(customer);
        Assert.Equal("Round Trip", customer!.CustomerName);
        Assert.Equal("round.trip@example.com", customer.Email);
    }

    [Fact]
    public async Task Concurrent_writes_are_not_lost_and_the_file_stays_valid()
    {
        using var ctx = new TestContext();
        var store = ctx.NewStore();
        var sales = new JsonSalesRepository(store);
        var before = store.Read(d => d.Customers.Count);

        var ids = new long[40];
        await Task.WhenAll(Enumerable.Range(0, ids.Length).Select(i => Task.Run(async () =>
        {
            ids[i] = await sales.CreateCustomerAsync(new CustomerDraft
            {
                FirstName = "Load",
                LastName = $"Test{i}",
                CustomerTypeId = 1,
            }, CancellationToken.None);
        })));

        Assert.Equal(ids.Length, ids.Distinct().Count());
        Assert.Equal(before + ids.Length, store.Read(d => d.Customers.Count));

        var onDisk = JsonSerializer.Deserialize<DemoData>(File.ReadAllText(ctx.LivePath), JsonContextStore.JsonOptions);
        Assert.Equal(before + ids.Length, onDisk!.Customers.Count);
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(ctx.LivePath)!, "*.tmp"));
    }

    [Fact]
    public void A_failed_change_leaves_the_data_untouched()
    {
        using var ctx = new TestContext();
        var store = ctx.NewStore();
        var before = store.Read(d => d.Customers.Count);

        Assert.Throws<InvalidOperationException>(() => store.Mutate(d =>
        {
            d.Customers.Add(new CustomerProfile { CustomerId = 999, CustomerName = "Half Done" });
            throw new InvalidOperationException("boom");
        }));

        Assert.Equal(before, store.Read(d => d.Customers.Count));
    }

    [Fact]
    public void Corrupt_file_is_kept_aside_and_the_seed_is_restored()
    {
        using var ctx = new TestContext();
        Directory.CreateDirectory(Path.GetDirectoryName(ctx.LivePath)!);
        File.WriteAllText(ctx.LivePath, "{ this is not json");

        var store = ctx.NewStore();
        Assert.True(store.Read(d => d.Entries.Count) > 0);
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(ctx.LivePath)!, "logbook.json.corrupt-*"));
    }

    [Fact]
    public async Task Reset_restores_the_seed()
    {
        using var ctx = new TestContext();
        var store = ctx.NewStore();
        var sales = new JsonSalesRepository(store);
        var before = store.Read(d => d.Customers.Count);
        await sales.CreateCustomerAsync(new CustomerDraft { FirstName = "Temp", LastName = "Person", CustomerTypeId = 1 }, CancellationToken.None);
        Assert.Equal(before + 1, store.Read(d => d.Customers.Count));

        store.Reset();

        Assert.Equal(before, store.Read(d => d.Customers.Count));
        Assert.Equal(before, ctx.NewStore().Read(d => d.Customers.Count));
    }

    [Fact]
    public void Computed_properties_are_not_written_to_the_file()
    {
        using var ctx = new TestContext();
        ctx.NewStore().Read(d => d.Entries.Count);
        var text = File.ReadAllText(ctx.LivePath);
        Assert.DoesNotContain("\"searchText\"", text);
        Assert.DoesNotContain("\"revisions\"", text);
        Assert.DoesNotContain("\"disposed\"", text);
    }
}
