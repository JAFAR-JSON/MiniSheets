namespace MiniSheets.Core.Model;

public class Workbook
{
    public Guid Id { get; } = Guid.NewGuid();
    public Sheet Sheet = new("Sheet1");
    public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
    public Dictionary<int, CellStyle> Styles { get; } = new();

    public Workbook() { }
    // Used when opening a file, the id has to stay the same as in the file.
    public Workbook(Guid id) { this.Id = id; }

    public Cell GetCell(CellKey cellKey)
    {
        return Sheet.GetCell(cellKey);
    }
}
