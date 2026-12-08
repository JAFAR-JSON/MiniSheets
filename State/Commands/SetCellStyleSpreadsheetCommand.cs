using MiniSheets.Core.Model;
using MiniSheets.Core.Formula;

namespace MiniSheets.State;

public class SetCellStyleSpreadsheetCommand : SpreadsheetCommand
{
    private readonly SpreadsheetEngine _spreadsheetEngine;
    private CellKey _cellKey;
    private CellStyle _currentStyle;
    private CellStyle _previousStyle;

    public SetCellStyleSpreadsheetCommand
        (SpreadsheetEngine spreadsheetEngine, CellKey cellKey, CellStyle style)
    {
        _spreadsheetEngine = spreadsheetEngine;
        _cellKey = cellKey;
        _currentStyle = style;
        _previousStyle = style; // So the compiler shuts up.
    }

    protected override void ExecuteInner()
    {
        _previousStyle = _spreadsheetEngine.GetCellStyle(_cellKey);
        _spreadsheetEngine.SetCellStyle(_cellKey, _currentStyle);
    }

    protected override void UnexecuteInner()
    {
        _spreadsheetEngine.SetCellStyle(_cellKey, _previousStyle);
    }
}
