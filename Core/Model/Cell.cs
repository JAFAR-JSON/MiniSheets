using MiniSheets.Core.Formula;

namespace MiniSheets.Core.Model;

/// <summary>
/// Represents the Cell, as defined in section 8.2.3;<br/>
/// Unlike in the Data Model, the cell also contains it's AstNode.
/// </summary>
public class Cell
{
    public string Raw { get; set; } = "";
    public int StyleId { get; set; } = 0;
    public AstNode? Ast { get; set; } = null;
    public CellValue Value { get; set; } = new CellValue.Empty();
}
