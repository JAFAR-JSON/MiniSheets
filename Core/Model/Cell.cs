using MiniSheets.Core.Formula;

namespace MiniSheets.Core.Model;

/// <summary>
/// Represents the Cell, as defined in section 8.2.3;<br/>
/// Unlike in the Data Model, the cell also contains it's AstNode.
/// </summary>
public class Cell
{
    public string Raw = "";
    public int StyleId = 0;
    public AstNode? Ast = null;
    public CellValue Value = new CellValue.Empty();
}
