namespace MiniSheets.Core.Model;

/// <summary>
/// Represents grid coordinates.<br/>
/// Column and row start from zero.
/// </summary>
public struct CellKey
{
    public int Column { get; set; }
    public int Row    { get; set; }

    public CellKey(int column, int row)
    {
        Column = column;
        Row = row;
    }
}
