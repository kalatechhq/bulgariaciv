namespace HexBG.Lenses;

/// <summary>
/// One lens reconciliation: the published official national total versus the sum of the
/// components the lens is built from. The comparison is exact at the published precision
/// (decimals), because the source workbooks store IEEE-754 doubles whose printed form carries
/// serialization noise far below the published rounding.
/// </summary>
public sealed record LensReconciliation(
    string LensId,
    string Measure,
    int Components,
    double ComponentSum,
    double PublishedTotal,
    int Decimals,
    bool Matches)
{
    public static LensReconciliation ForSum(string lensId, string measure, IReadOnlyList<double> components, double publishedTotal, int decimals)
    {
        var sum = components.Sum();
        return new LensReconciliation(
            lensId,
            measure,
            components.Count,
            sum,
            publishedTotal,
            decimals,
            Math.Round(sum, decimals) == Math.Round(publishedTotal, decimals));
    }

    /// <summary>The build fails when the components do not sum to the published total (docs/METHOD.md).</summary>
    public void EnsureMatches()
    {
        if (!this.Matches)
        {
            throw new InvalidDataException(
                $"Reconciliation failed for lens '{this.LensId}' ({this.Measure}): {this.Components} components sum to " +
                $"{this.ComponentSum} but the published total is {this.PublishedTotal} (compared at {this.Decimals} decimals)");
        }
    }

    public string Describe() =>
        $"{this.Components} components sum {this.ComponentSum} vs published {this.PublishedTotal} at {this.Decimals} decimals => {(this.Matches ? "OK" : "MISMATCH")} ({this.Measure})";
}
