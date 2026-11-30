namespace MiniSheets.Core.Model;

// I think it is very important to keep the classes defined in the Data Model
// as close to the specification as possible. This part of the project is rather detailed,
// and is presumably going to be used pretty much every where, hence the more it deviates from
// it's definition from the specification, the harder it is to reason about.
// The structure should remain the same, however, some additional helper functions or fields,
// or whatever are not entirely unwelcome.
public class Sheet
{
    // public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = "";

    public Dictionary<CellKey, Cell> Cells   { get; } = new();
    public Dictionary<int, int> ColumnWidths { get; } = new(); // NOT_SPECIFICATION: The names of these fields.
    public Dictionary<int, int> RowHeights   { get; } = new(); // NOT_SPECIFICATION: The names of these fields.

    public Sheet() { }
    public Sheet(string name) { this.Name = name; }

    // Used when opening a file, the id has to stay the same as in the file.
    // public Sheet(Guid id, string name) { this.Id = id; this.Name = name; }

    public Cell GetCell(CellKey cellKey)
    {
        if (Cells.TryGetValue(cellKey, out Cell? cell) && cell is not null)
        {
            return cell;
        }

        Cell newCell = new Cell();
        Cells[cellKey] = newCell;
        return newCell;
    }

    public int GetFarthestInitializedColumn
    {
        get
        {
            return Cells.Keys
                .Select(key => key.Column)
                .DefaultIfEmpty(0)
                .Max();
        }
    }

    public int GetFarthestInitializedRow
    {
        get
        {
            return Cells.Keys
                .Select(key => key.Row)
                .DefaultIfEmpty(0)
                .Max();
        }
    }
}
