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

    protected override SpreadsheetEvent ExecuteInner()
    {
        _previousStyle = _spreadsheetEngine.GetCellStyle(_cellKey);
        return _spreadsheetEngine.SetCellStyle(_cellKey, _currentStyle);
    }

    protected override SpreadsheetEvent UnexecuteInner()
    {
        return _spreadsheetEngine.SetCellStyle(_cellKey, _previousStyle);
    }
}
