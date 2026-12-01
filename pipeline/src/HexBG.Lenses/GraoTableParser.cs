using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HexBG.Lenses;

/// <summary>
/// Parses the ГРАО register tables (https://www.grao.bg/tables.html): plain-text files in
/// windows-1251 with CRLF line endings, pipe-delimited ASCII-art tables. The settlement
/// table (t41nm) has one block per obshtina; the municipality table (t41ob) one block per
/// oblast. `в т.ч.р-н …` rayon sub-rows are not settlement rows and are skipped. Structural
/// surprises (missing or inconsistent date line, wrong field count, non-numeric counts,
/// missing printed block total) throw <see cref="InvalidDataException"/>.
/// </summary>
public static class GraoTableParser
{
    private const string ObshtinaTotalMarker = "ВсBulgaria за общината";
    private const string OblastTotalMarker = "ВсBulgaria за областта";
    private const string RayonMarker = "в т.ч.";

    private static readonly Regex DateLine = new(@"^дата\s+(?<date>\d{2}\.\d{2}\.\d{4})$", RegexOptions.Compiled);
    private static readonly Regex ObshtinaHeader = new(@"^област\s+(?<oblast>.+?)\s+община\s+(?<obshtina>.+)$", RegexOptions.Compiled);
    private static readonly Regex OblastHeader = new(@"^област\s+(?<oblast>.+)$", RegexOptions.Compiled);

    private static readonly string[] SettlementPrefixes = { "ГР.", "С.", "МАН." };

    private static readonly Encoding Windows1251 = CreateWindows1251();

    /// <summary>Parses a t41nm settlement table (oblast + obshtina + settlement rows).</summary>
    /// <param name="path">Cache path of the windows-1251 .txt table.</param>
    /// <returns>The parsed table: snapshot date and one block per obshtina.</returns>
    public static GraoSettlementTable ParseSettlementTable(string path)
    {
        DateOnly? snapshot = null;
        var blocks = new List<GraoObshtinaBlock>();
        string? oblast = null;
        string? obshtina = null;
        List<GraoSettlementRow>? rows = null;
        GraoObshtinaTotal? printed = null;
        var seenDataRow = false;

        foreach (var line in ReadLines(path))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            var dateMatch = DateLine.Match(trimmed);
            if (dateMatch.Success)
            {
                snapshot = ParseDate(dateMatch.Groups["date"].Value, snapshot, path);
                continue;
            }

            var obshtinaMatch = ObshtinaHeader.Match(trimmed);
            if (obshtinaMatch.Success)
            {
                FinalizeSettlementBlock();
                oblast = obshtinaMatch.Groups["oblast"].Value;
                obshtina = obshtinaMatch.Groups["obshtina"].Value;
                rows = new List<GraoSettlementRow>();
                printed = null;
                seenDataRow = false;
                continue;
            }

            if (trimmed.StartsWith('-'))
            {
                continue; // ASCII-art separator
            }

            if (trimmed.StartsWith('|'))
            {
                if (oblast is null)
                {
                    throw new InvalidDataException($"pipe row outside any област/община block in {path}: {trimmed}");
                }

                var fields = trimmed.Split('|');
                var name = fields.Length > 1 ? fields[1].Trim() : string.Empty;
                if (name.StartsWith(ObshtinaTotalMarker, StringComparison.Ordinal))
                {
                    if (fields.Length != 6)
                    {
                        throw new InvalidDataException($"printed obshtina total with wrong field count in {path}: {trimmed}");
                    }

                    printed = new GraoObshtinaTotal(
                        ParseInt(fields[2], trimmed),
                        ParseInt(fields[3], trimmed),
                        ParseInt(fields[4], trimmed));
                    continue;
                }

                if (name.StartsWith(RayonMarker, StringComparison.Ordinal))
                {
                    continue; // rayon sub-row of a city, not a settlement
                }

                if (fields.Length == 6 && IsInt(fields[2]) && IsInt(fields[3]) && IsInt(fields[4]))
                {
                    seenDataRow = true;
                    rows!.Add(new GraoSettlementRow(
                        name,
                        SettlementPrefix(name),
                        StripPrefix(name),
                        int.Parse(fields[2].Trim(), CultureInfo.InvariantCulture),
                        int.Parse(fields[3].Trim(), CultureInfo.InvariantCulture),
                        int.Parse(fields[4].Trim(), CultureInfo.InvariantCulture)));
                }
                else if (seenDataRow)
                {
                    throw new InvalidDataException($"malformed settlement row in {path}: {trimmed}");
                }

                // otherwise: ASCII-art column header row, skipped
            }

            // title lines and anything else are not table structure
        }

        FinalizeSettlementBlock();

        if (snapshot is null)
        {
            throw new InvalidDataException($"missing 'дата dd.MM.yyyy' line in {path}");
        }

        return new GraoSettlementTable(snapshot.Value, blocks);

        void FinalizeSettlementBlock()
        {
            if (oblast is null)
            {
                return;
            }

            if (printed is null)
            {
                throw new InvalidDataException($"obshtina block '{oblast} / {obshtina}' in {path} has no printed '{ObshtinaTotalMarker}' total");
            }

            blocks.Add(new GraoObshtinaBlock(oblast, obshtina!, rows ?? [], printed));
            oblast = null;
            obshtina = null;
            rows = null;
            printed = null;
            seenDataRow = false;
        }
    }

    /// <summary>Parses a t41ob municipality table (oblast blocks of obshtina rows).</summary>
    /// <param name="path">Cache path of the windows-1251 .txt table.</param>
    /// <returns>The parsed table: snapshot date and one block per oblast.</returns>
    public static GraoMunicipalityTable ParseMunicipalityTable(string path)
    {
        DateOnly? snapshot = null;
        var blocks = new List<GraoOblastBlock>();
        string? oblast = null;
        List<GraoMunicipalityRow>? rows = null;
        GraoOblastTotal? printed = null;
        var seenDataRow = false;

        foreach (var line in ReadLines(path))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            var dateMatch = DateLine.Match(trimmed);
            if (dateMatch.Success)
            {
                snapshot = ParseDate(dateMatch.Groups["date"].Value, snapshot, path);
                continue;
            }

            var oblastMatch = OblastHeader.Match(trimmed);
            if (oblastMatch.Success)
            {
                FinalizeMunicipalityBlock();
                oblast = oblastMatch.Groups["oblast"].Value;
                rows = new List<GraoMunicipalityRow>();
                printed = null;
                seenDataRow = false;
                continue;
            }

            if (trimmed.StartsWith('-'))
            {
                continue; // ASCII-art separator
            }

            if (trimmed.StartsWith('|'))
            {
                if (oblast is null)
                {
                    throw new InvalidDataException($"pipe row outside any област block in {path}: {trimmed}");
                }

                var fields = trimmed.Split('|');
                var name = fields.Length > 1 ? fields[1].Trim() : string.Empty;
                if (name.StartsWith(OblastTotalMarker, StringComparison.Ordinal))
                {
                    if (fields.Length != 12)
                    {
                        throw new InvalidDataException($"printed oblast total with wrong field count in {path}: {trimmed}");
                    }

                    printed = new GraoOblastTotal(
                        ParseInt(fields[2], trimmed),
                        ParseInt(fields[3], trimmed),
                        ParseInt(fields[7], trimmed));
                    continue;
                }

                if (fields.Length == 12 && IsInt(fields[2]) && Enumerable.Range(3, 8).All(i => IsInt(fields[i])))
                {
                    seenDataRow = true;
                    var permanent = Enumerable.Range(3, 4).Select(i => int.Parse(fields[i].Trim(), CultureInfo.InvariantCulture)).ToArray();
                    var present = Enumerable.Range(7, 4).Select(i => int.Parse(fields[i].Trim(), CultureInfo.InvariantCulture)).ToArray();
                    rows!.Add(new GraoMunicipalityRow(
                        name,
                        int.Parse(fields[2].Trim(), CultureInfo.InvariantCulture),
                        permanent,
                        present));
                }
                else if (seenDataRow)
                {
                    throw new InvalidDataException($"malformed obshtina row in {path}: {trimmed}");
                }

                // otherwise: ASCII-art column header row, skipped
            }
        }

        FinalizeMunicipalityBlock();

        if (snapshot is null)
        {
            throw new InvalidDataException($"missing 'дата dd.MM.yyyy' line in {path}");
        }

        return new GraoMunicipalityTable(snapshot.Value, blocks);

        void FinalizeMunicipalityBlock()
        {
            if (oblast is null)
            {
                return;
            }

            if (printed is null)
            {
                throw new InvalidDataException($"oblast block '{oblast}' in {path} has no printed '{OblastTotalMarker}' total");
            }

            blocks.Add(new GraoOblastBlock(oblast, rows ?? [], printed));
            oblast = null;
            rows = null;
            printed = null;
            seenDataRow = false;
        }
    }

    private static IEnumerable<string> ReadLines(string path) =>
        Windows1251.GetString(File.ReadAllBytes(path)).Split('\n').Select(l => l.TrimEnd('\r'));

    private static DateOnly ParseDate(string text, DateOnly? snapshot, string path)
    {
        if (!DateOnly.TryParseExact(text, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw new InvalidDataException($"unparseable snapshot date '{text}' in {path}");
        }

        if (snapshot is { } existing && existing != date)
        {
            throw new InvalidDataException($"inconsistent snapshot dates in {path}: {existing:dd.MM.yyyy} vs {date:dd.MM.yyyy}");
        }

        return date;
    }

    private static bool IsInt(string field) =>
        field.Trim() is { Length: > 0 } trimmed && int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out _);

    private static int ParseInt(string field, string line) =>
        int.TryParse(field.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new InvalidDataException($"non-numeric count '{field.Trim()}' in row: {line}");

    private static string SettlementPrefix(string name) =>
        SettlementPrefixes.FirstOrDefault(p => name.StartsWith(p, StringComparison.Ordinal)) ?? string.Empty;

    private static string StripPrefix(string name)
    {
        var prefix = SettlementPrefix(name);
        return prefix.Length == 0 ? name : name[prefix.Length..];
    }

    private static Encoding CreateWindows1251()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(1251);
    }
}
