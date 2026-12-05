using MiniSheets.Core.Model;
using MiniSheets.Core.Formula;

namespace MiniSheets.State;

public class SetCellTextSpreadsheetCommand : SpreadsheetCommand
{
    private readonly SpreadsheetEngine _spreadsheetEngine;
    private CellKey _cellKey;
    private string  _currentText;
    private string  _previousText = "";

    public SetCellTextSpreadsheetCommand
        (SpreadsheetEngine spreadsheetEngine, CellKey cellKey, string text)
    {
        _spreadsheetEngine = spreadsheetEngine;
        _cellKey = cellKey;
        _currentText = text;
    }

    protected override void ExecuteInner()
    {
        _previousText = _spreadsheetEngine.GetRawCellText(_cellKey);
        _spreadsheetEngine.SetCellText(_cellKey, _currentText);
    }

    protected override void UnexecuteInner()
    {
        _spreadsheetEngine.SetCellText(_cellKey, _previousText);
    }
}
