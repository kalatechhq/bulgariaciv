namespace HexBG.Sources;

/// <summary>
/// The sources registry. Built-in entries are the sources listed in docs/SOURCES.md;
/// tests can register additional fixture sources.
/// </summary>
public sealed class SourceRegistry
{
    public const string EkatteId = "ekatte";

    private readonly Dictionary<string, SourceEntry> _sources;

    public SourceRegistry(IEnumerable<SourceEntry>? additional = null, bool includeBuiltIn = true)
    {
        _sources = new Dictionary<string, SourceEntry>(StringComparer.OrdinalIgnoreCase);
        if (includeBuiltIn)
        {
            foreach (var entry in BuiltIn())
                _sources[entry.Id] = entry;
        }
        if (additional is not null)
        {
            foreach (var entry in additional)
                _sources[entry.Id] = entry;
        }
    }

    public static SourceRegistry Default => new();

    public IReadOnlyCollection<SourceEntry> Sources => _sources.Values.OrderBy(s => s.Id, StringComparer.OrdinalIgnoreCase).ToList();

    public SourceEntry Get(string id) =>
        _sources.TryGetValue(id, out var entry)
            ? entry
            : throw new KeyNotFoundException($"Unknown source '{id}'. Registered: {string.Join(", ", _sources.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase))}");

    private static IEnumerable<SourceEntry> BuiltIn() => new[]
    {
        new SourceEntry(
            EkatteId,
            "ЕКАТТЕ classifier — EK_* files (NSI, Ekatte.zip)",
            "https://www.nsi.bg/nrnm/ekatte/zip/download?files_type=json",
            License: "NSI Licence v2.0 (attribution) — see docs/SOURCES.md",
            Notes: "Join spine for every dataset: ЕКАТТЕ codes.",
            FileName: "Ekatte.zip"),
    };
}
