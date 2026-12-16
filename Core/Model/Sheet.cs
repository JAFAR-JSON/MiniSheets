namespace MiniSheets.Core.Model;

using MiniSheets.Shared;

/// <summary>
/// Represents the Sheet, as defined in section 8.2.2;<br/>
/// Id has been removed, since multiple sheets are not represented.
/// </summary>
public class Sheet
{
    // public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = "";

    public Dictionary<CellKey, Cell> Cells   { get; } = new();
    public Dictionary<int, int> ColumnWidths { get; } = new(); // NOT_SPECIFICATION: The names of these fields.
    public Dictionary<int, int> RowHeights   { get; } = new(); // NOT_SPECIFICATION: The names of these fields.

    public Sheet() { }
    public Sheet(string name) { this.Name = name; }

    public Cell GetCell(CellKey cellKey)
    {
        if (cellKey.Column < 0
            || cellKey.Column > 702
            || cellKey.Row < 0
            || cellKey.Row > 10_000)
            throw new ArgumentOutOfRangeException("Provided cellKey is out of range of the Sheet's grid.");

        if (Cells.TryGetValue(cellKey, out Cell? cell) && cell is not null)
        {
            return cell;
        }

        Cell newCell = new Cell();
        Cells[cellKey] = newCell;
        return newCell;
    }

    public string GetRange()
    {
        var populatedCells = Cells
            .Where(pair => pair.Value.Value is not CellValue.Empty)
            .Select(pair => pair.Key)
            .ToList();

        if (populatedCells.Count == 0)
            return "";

        var firstColumn = populatedCells.Min(key => key.Column);
        var firstRow = populatedCells.Min(key => key.Row);
        var lastRow = populatedCells.Max(key => key.Row);
        var lastColumn = populatedCells.Max(key => key.Column);

        if (firstColumn == lastColumn && firstRow == lastRow)
            return $"{ColumnEncodingConverter.Encode(firstColumn)}{firstRow}";

        return $"A1:{ColumnEncodingConverter.Encode(lastColumn)}{lastRow}";
    }
}
