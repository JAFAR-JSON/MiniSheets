namespace MiniSheets.Core.Model;

/// <summary>
/// Represents grid coordinates.<br/>
/// Columns start from zero and rows start from one.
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
