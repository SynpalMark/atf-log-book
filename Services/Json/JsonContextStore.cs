using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace AtfLogBook.Services.Json;

/// <summary>
/// Keeps the demo data in one JSON file. Every read and write goes through a single lock.
/// A write goes to a temp file in the same folder, is flushed, and then replaces the live file,
/// so a crash never leaves a half-written logbook.json. When the file is missing it is
/// created from the checked-in seed.
/// </summary>
public sealed class JsonContextStore
{
    private readonly object _gate = new();
    private readonly string _path;
    private readonly string _seedPath;
    private DemoData? _data;

    public JsonContextStore(string path, string seedPath)
    {
        _path = Path.GetFullPath(path);
        _seedPath = Path.GetFullPath(seedPath);
    }

    public string FilePath => _path;

    /// <summary>Serializer settings. Read-only (computed) properties are not written to the file.</summary>
    public static JsonSerializerOptions JsonOptions { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver().WithAddedModifier(info =>
            {
                foreach (var property in info.Properties)
                {
                    if (property.Set is null)
                        property.ShouldSerialize = static (_, _) => false;
                }
            }),
        };
        return options;
    }

    public static T Clone<T>(T value) =>
        JsonSerializer.Deserialize<T>(JsonSerializer.SerializeToUtf8Bytes(value, JsonOptions), JsonOptions)!;

    /// <summary>Runs a read against a private copy of the data.</summary>
    public T Read<T>(Func<DemoData, T> read)
    {
        lock (_gate)
        {
            return read(Clone(Current()));
        }
    }

    /// <summary>
    /// Runs a change against a private copy and saves it. If the change throws, nothing is
    /// saved and the stored data is unchanged.
    /// </summary>
    public T Mutate<T>(Func<DemoData, T> change)
    {
        lock (_gate)
        {
            var working = Clone(Current());
            var result = change(working);
            Save(working);
            _data = working;
            return result;
        }
    }

    public void Mutate(Action<DemoData> change) =>
        Mutate<object?>(data =>
        {
            change(data);
            return null;
        });

    /// <summary>Throws away the current data and restores the seed.</summary>
    public void Reset()
    {
        lock (_gate)
        {
            var seeded = ReadSeed();
            Save(seeded);
            _data = seeded;
        }
    }

    private DemoData Current() => _data ??= Load();

    private DemoData Load()
    {
        if (File.Exists(_path))
        {
            try
            {
                var existing = JsonSerializer.Deserialize<DemoData>(File.ReadAllText(_path, Encoding.UTF8), JsonOptions);
                if (existing is not null)
                    return existing;
            }
            catch (JsonException)
            {
                // Fall through: keep the unreadable file for inspection and start from the seed.
            }

            File.Move(_path, $"{_path}.corrupt-{DateTime.Now:yyyyMMddHHmmss}", overwrite: true);
        }

        var seeded = ReadSeed();
        Save(seeded);
        return seeded;
    }

    private DemoData ReadSeed()
    {
        if (!File.Exists(_seedPath))
            throw new FileNotFoundException($"The demo seed file was not found: {_seedPath}", _seedPath);
        return JsonSerializer.Deserialize<DemoData>(File.ReadAllText(_seedPath, Encoding.UTF8), JsonOptions)
            ?? throw new InvalidDataException($"The demo seed file is empty: {_seedPath}");
    }

    private void Save(DemoData data)
    {
        var directory = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(directory);
        var temp = Path.Combine(directory, $".{Path.GetFileName(_path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, data, JsonOptions);
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(_path))
                File.Replace(temp, _path, destinationBackupFileName: null);
            else
                File.Move(temp, _path);
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }
}
