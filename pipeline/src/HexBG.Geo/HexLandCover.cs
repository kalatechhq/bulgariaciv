namespace HexBG.Geo;

/// <summary>Per-hex land-cover class shares (fractions of the classified raster cells).</summary>
/// <param name="HexId">The hex id.</param>
/// <param name="ClassShares">CLC class code to share, or null when the hex has no classified raster cell (missing is null, never zero).</param>
public sealed record HexLandCover(string HexId, IReadOnlyDictionary<int, double>? ClassShares)
{
    /// <summary>Gets the class with the largest share (ties broken by the lowest class code); null when <see cref="ClassShares"/> is null.</summary>
    public int? DominantClassCode =>
        this.ClassShares is null || this.ClassShares.Count == 0
            ? null
            : this.ClassShares.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
}
