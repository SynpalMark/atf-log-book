namespace AtfLogBook.Services.Json;

/// <summary>
/// Where the demo keeps its data. Both paths are relative to the content root unless absolute.
/// </summary>
public sealed class ContextOptions
{
    public const string SectionName = "Context";

    /// <summary>The live data file. Created from the seed when it does not exist.</summary>
    public string Path { get; set; } = "context/logbook.json";

    /// <summary>The checked-in synthetic seed that "Reset demo data" restores.</summary>
    public string SeedPath { get; set; } = "seed/logbook.seed.json";
}
