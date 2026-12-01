namespace HexBG.Lenses;

/// <summary>
/// One obshtina row of a t41ob table: the obshtina name, its settlement count and the four
/// permanent-address columns followed by the four present-address columns (column 0 of each
/// group is the printed group total).
/// </summary>
public sealed record GraoMunicipalityRow(string Obshtina, int SettlementCount, IReadOnlyList<int> PermanentColumns, IReadOnlyList<int> PresentColumns)
{
    public int PermanentTotal => this.PermanentColumns[0];

    public int PresentTotal => this.PresentColumns[0];
}
