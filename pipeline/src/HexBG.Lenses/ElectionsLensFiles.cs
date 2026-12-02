using System.Text.Json.Nodes;

namespace HexBG.Lenses;

/// <summary>
/// Builds the web-app lens files (pipeline/out/lenses/*.json, the contract of web/src/lenses.ts)
/// for one elections round: a turnout lens and a leading candidate/party share lens, both at hex
/// level, keyed by hex id, carrying the round's year label and manifest sourceIds. Missing values
/// are null, never zero.
/// </summary>
public static class ElectionsLensFiles
{
    public static IReadOnlyList<(string FileName, JsonObject Json)> ForRound(ElectionsLensResult result)
    {
        var turnout = LensJson(
            id: result.RoundId + "-turnout",
            titleBg: "Избирателна активност — " + result.TitleBg,
            titleEn: "Turnout — " + result.TitleEn,
            unitBg: "дял гласували от избирателите",
            unitEn: "voted share of registered voters",
            palette: "viridis",
            result,
            value: cell => cell.Turnout,
            format: "percent");
        var leader = LensJson(
            id: result.RoundId + "-leader",
            titleBg: "Водещ кандидат или партия — " + result.TitleBg,
            titleEn: "Leading candidate or party — " + result.TitleEn,
            unitBg: "дял от действителните гласове",
            unitEn: "share of valid votes",
            palette: "plasma",
            result,
            value: cell => cell.LeadingShare,
            format: "percent");
        return new[]
        {
            (result.RoundId + "-turnout.json", turnout),
            (result.RoundId + "-leader.json", leader),
        };
    }

    private static JsonObject LensJson(
        string id,
        string titleBg,
        string titleEn,
        string unitBg,
        string unitEn,
        string palette,
        ElectionsLensResult result,
        Func<AggregateCell, double?> value,
        string? format = null)
    {
        var values = new JsonObject();
        foreach (var (hexId, cell) in result.ByHex.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            var v = value(cell);
            values[hexId] = v is null ? null : JsonValue.Create(Math.Round(v.Value, 6));
        }

        var fileName = id + ".json";
        var json = new JsonObject
        {
            ["id"] = id,
            ["level"] = "hex",
            ["year"] = result.Year,
            ["palette"] = palette,
            ["titles"] = new JsonObject { ["bg"] = titleBg, ["en"] = titleEn },
            ["unit"] = new JsonObject { ["bg"] = unitBg, ["en"] = unitEn },
            ["group"] = "elections",
            ["sourceIds"] = new JsonArray(result.SourceId),
            ["file"] = fileName,
            ["values"] = values,
        };
        if (format is not null)
        {
            json["format"] = format;
        }

        return json;
    }
}
