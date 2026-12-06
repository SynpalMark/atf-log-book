using AtfLogBook.Models;
using AtfLogBook.Services.Json;

namespace AtfLogBook.Tests;

/// <summary>A throw-away context folder (live file + copy of the real seed) for one test.</summary>
public sealed class TestContext : IDisposable
{
    public string Folder { get; } = Path.Combine(Path.GetTempPath(), "atf-log-book-tests-" + Guid.NewGuid().ToString("N"));
    public string LivePath => Path.Combine(Folder, "context", "logbook.json");
    public string SeedPath => Path.Combine(Folder, "seed", "logbook.seed.json");

    public TestContext()
    {
        LogBookRow.ImporterName = "Harbor Imports LLC";
        Directory.CreateDirectory(Path.GetDirectoryName(SeedPath)!);
        File.Copy(Path.Combine(AppContext.BaseDirectory, "seed", "logbook.seed.json"), SeedPath);
    }

    public JsonContextStore NewStore() => new(LivePath, SeedPath);

    public void Dispose()
    {
        if (Directory.Exists(Folder))
            Directory.Delete(Folder, recursive: true);
    }
}
