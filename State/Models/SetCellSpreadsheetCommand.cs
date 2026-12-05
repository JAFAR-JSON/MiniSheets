using System.Diagnostics;
using MiniSheets.Core.Model;
using MiniSheets.Core.Formula;

namespace MiniSheets.State;

public class SetCellSpreadsheetCommand : ISpreadsheetCommand
{
    private readonly SpreadsheetEngine _spreadsheetEngine;
    private CellKey _currentCellKey;
    private string  _currentText;

    public SetCellSpreadsheetCommand
        (SpreadsheetEngine spreadsheetEngine, CellKey cellKey, string text)
    {
        _spreadsheetEngine = spreadsheetEngine;
        _currentCellKey = cellKey;
        _currentText = text;
    }

    public void SetCellText(CellKey cellKey, string text)
    {
        _currentCellKey = cellKey;
        _currentText = text;
    }

    public void Execute()
        => _spreadsheetEngine.SetCellText(_currentCellKey, _currentText);

    public void Unexecute()
    {
        throw new UnreachableException("Operation is not implemented.");
    }
}
