using System.Globalization;

using System.IO.Compression;

using System.Text;

namespace HexBG.Lenses;

/// <summary>
/// Loads one ЦИК open-data export.zip (the "Актуализирана база данни" accepted by ЦИК decision
/// 416-ПВР/27.10.2026): semicolon-separated UTF-8 .txt files sections/protocols/votes plus the
/// party (and candidate) nomenclature, all inside one folder of the zip. Sections are keyed to
/// ЕКАТТЕ and carry lon/lat. The column layouts are the ones published in each export's readme
/// and verified against the official national totals (see CikRound).
/// </summary>
public static class CikExport
{
    public static ElectionRound Load(string zipPath, CikRound round)
    {
        using var zip = ZipFile.OpenRead(zipPath);
        var dbPrefix = DbPrefix(zip, zipPath);

        var sections = ParseSections(ReadLines(zip, dbPrefix, "sections_"));
        var protocols = ParseProtocols(ReadLines(zip, dbPrefix, "protocols_"), round.Kind);
        var votes = ParseVotes(ReadLines(zip, dbPrefix, "votes_"), round.Kind);
        var parties = ParseNameTable(ReadLines(zip, dbPrefix, "cik_parties_"), 0, 1);
        var candidateNames = round.Kind == ElectionKind.Presidential
            ? ParseNameTable(ReadLines(zip, dbPrefix, "cik_candidates_"), 0, 3)
            : new Dictionary<int, string>();
        var localParties = round.Kind == ElectionKind.Parliamentary
            ? ParseLocalParties(ReadLines(zip, dbPrefix, "local_parties_"))
            : new Dictionary<(string Rik, int Number), string>();

        var result = new List<ElectionSection>(sections.Count);
        foreach (var section in sections)
        {
            if (!protocols.TryGetValue(section.SectionCode, out var protocol))
            {
                throw new InvalidDataException($"Section {section.SectionCode} has no protocol row in the export of {round.Id}");
            }

            if (!votes.TryGetValue(section.SectionCode, out var sectionVotes))
            {
                throw new InvalidDataException($"Section {section.SectionCode} has no votes row in the export of {round.Id}");
            }

            result.Add(section with
            {
                Lists = protocol.Lists,
                Added = protocol.Added,
                Voted = protocol.Voted,
                ValidVotes = protocol.ValidVotes,
                Votes = sectionVotes.Select(v => v with { Name = ResolveName(v.Number, section.AdminId, parties, candidateNames, localParties, round) }).ToList(),
            });
        }

        var sectionCodes = new HashSet<string>(sections.Select(s => s.SectionCode), StringComparer.Ordinal);
        foreach (var code in votes.Keys)
        {
            if (!sectionCodes.Contains(code))
            {
                throw new InvalidDataException($"Votes row for unknown section {code} in the export of {round.Id}");
            }
        }

        return new ElectionRound(round, result);
    }

    private static string ResolveName(
        int number,
        string adminId,
        Dictionary<int, string> parties,
        Dictionary<int, string> candidateNames,
        Dictionary<(string Rik, int Number), string> localParties,
        CikRound round)
    {
        if (round.Kind == ElectionKind.Presidential)
        {
            return candidateNames.TryGetValue(number, out var candidate) ? candidate
                : parties.TryGetValue(number, out var partyName) ? partyName
                : throw new InvalidDataException($"Unknown candidate/party number {number} in the export of {round.Id}");
        }

        return localParties.TryGetValue((adminId, number), out var local) ? local
            : parties.TryGetValue(number, out var nationalParty) ? nationalParty
            : throw new InvalidDataException($"Unknown party number {number} in RIK {adminId} in the export of {round.Id}");
    }

    private static string DbPrefix(ZipArchive zip, string zipPath)
    {
        var entry = zip.Entries.FirstOrDefault(e =>
            e.FullName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) &&
            Path.GetFileName(e.FullName).StartsWith("sections_", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException($"No sections_*.txt found in {zipPath}");
        var fileName = Path.GetFileName(entry.FullName);
        return entry.FullName[..(entry.FullName.Length - fileName.Length)];
    }

    private static List<string> ReadLines(ZipArchive zip, string dbPrefix, string filePrefix)
    {
        var entry = zip.Entries.FirstOrDefault(e =>
            e.FullName.StartsWith(dbPrefix, StringComparison.Ordinal) &&
            Path.GetFileName(e.FullName).StartsWith(filePrefix, StringComparison.OrdinalIgnoreCase) &&
            e.FullName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException($"No {filePrefix}*.txt found in {dbPrefix} of the export");
        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
        return reader.ReadToEnd()
            .Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => line.Length > 0)
            .ToList();
    }

    private static List<ElectionSection> ParseSections(List<string> lines)
    {
        var rows = new List<ElectionSection>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            var f = line.Split(';');
            if (f.Length < 11)
            {
                throw new InvalidDataException($"Malformed sections row with {f.Length} fields: {line}");
            }

            // the address may itself contain ';', so lon/lat are read from the end of the row
            var code = f[0];
            if (!seen.Add(code))
            {
                throw new InvalidDataException($"Duplicate section code {code} in sections");
            }

            rows.Add(new ElectionSection(
                SectionCode: code,
                Ekatte: f[3],
                Lon: ParseDoubleOrNull(f[f.Length - 5]),
                Lat: ParseDoubleOrNull(f[f.Length - 4]),
                AdminId: f[1],
                AdminName: f[2],
                SettlementName: f[4],
                Lists: 0,
                Added: 0,
                Voted: 0,
                ValidVotes: 0,
                Votes: Array.Empty<CandidateVotes>()));
        }

        return rows;
    }

    private static Dictionary<string, ProtocolRow> ParseProtocols(List<string> lines, ElectionKind kind)
    {
        var rows = new Dictionary<string, ProtocolRow>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            var f = line.Split(';');
            var form = f[0];
            var code = f[1];

            // machine-data rows (forms 32/41) repeat what the section's main form already carries
            if (kind == ElectionKind.Presidential && form is "32" or "41")
            {
                continue;
            }

            if (rows.ContainsKey(code))
            {
                throw new InvalidDataException($"Duplicate protocol row for section {code} (form {form})");
            }

            var minFields = kind == ElectionKind.Presidential ? 24 : 19;
            if (f.Length < minFields)
            {
                throw new InvalidDataException($"Malformed protocol row for section {code} (form {form}): {f.Length} fields");
            }

            long lists;
            long added;
            long voted;
            long valid;
            if (kind == ElectionKind.Presidential)
            {
                lists = ParseLong(f[8]);
                added = ParseLong(f[9]);
                voted = ParseLong(f[10]);
                valid = form switch
                {
                    "24" or "28" or "30" => ParseLong(f[14]),
                    "25" or "29" => ParseLong(f[13]),
                    "26" => ParseLong(f[14]) + ParseLong(f[18]) + ParseLong(f[19]) + ParseLong(f[22]) + ParseLong(f[23]),
                    _ => throw new InvalidDataException($"Unknown presidential protocol form {form} for section {code}"),
                };
            }
            else
            {
                lists = ParseLong(f[7]);
                added = ParseLong(f[8]);
                voted = ParseLong(f[9]);
                valid = form switch
                {
                    "24" or "28" => ParseLong(f[14]) + ParseLong(f[15]),
                    "26" or "30" => ParseLong(f[14]) + ParseLong(f[15]) + ParseLong(f[17]) + ParseLong(f[18]),
                    _ => throw new InvalidDataException($"Unknown parliamentary protocol form {form} for section {code}"),
                };
            }

            rows[code] = new ProtocolRow(lists, added, voted, valid);
        }

        return rows;
    }

    private static Dictionary<string, List<CandidateVotes>> ParseVotes(List<string> lines, ElectionKind kind)
    {
        var rows = new Dictionary<string, List<CandidateVotes>>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            var f = line.Split(';');
            int sectionIndex;
            int groupStart;
            int stride;
            if (kind == ElectionKind.Presidential)
            {
                // section; admin; then per candidate pair: number; valid; paper; machine total; machine 1; machine 2
                sectionIndex = 0;
                groupStart = 2;
                stride = 6;
            }
            else
            {
                // form; section; RIK; then per party (RIK-local numbering): number; valid; paper; machine
                sectionIndex = 1;
                groupStart = 3;
                stride = 4;
            }

            var code = f[sectionIndex];
            var votes = new List<CandidateVotes>();
            for (var i = groupStart; i + 1 < f.Length; i += stride)
            {
                votes.Add(new CandidateVotes(int.Parse(f[i], CultureInfo.InvariantCulture), string.Empty, ParseLong(f[i + 1])));
            }

            if (rows.ContainsKey(code))
            {
                throw new InvalidDataException($"Duplicate votes row for section {code}");
            }

            rows[code] = votes;
        }

        return rows;
    }

    private static Dictionary<int, string> ParseNameTable(List<string> lines, int numberColumn, int nameColumn)
    {
        var result = new Dictionary<int, string>();
        foreach (var line in lines)
        {
            var f = line.Split(';');
            if (f.Length <= nameColumn)
            {
                throw new InvalidDataException($"Malformed nomenclature row with {f.Length} fields: {line}");
            }

            result[int.Parse(f[numberColumn], CultureInfo.InvariantCulture)] = f[nameColumn];
        }

        return result;
    }

    private static Dictionary<(string Rik, int Number), string> ParseLocalParties(List<string> lines)
    {
        var result = new Dictionary<(string, int), string>();
        foreach (var line in lines)
        {
            var f = line.Split(';');
            if (f.Length < 4)
            {
                throw new InvalidDataException($"Malformed local parties row with {f.Length} fields: {line}");
            }

            result[(f[0], int.Parse(f[2], CultureInfo.InvariantCulture))] = f[3];
        }

        return result;
    }

    private static double? ParseDoubleOrNull(string value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

    private static long ParseLong(string value) =>
        value.Length == 0 ? 0 : long.Parse(value, CultureInfo.InvariantCulture);

    private sealed record ProtocolRow(long Lists, long Added, long Voted, long ValidVotes);
}
