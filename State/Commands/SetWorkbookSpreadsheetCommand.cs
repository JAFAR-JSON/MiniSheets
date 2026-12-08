using MiniSheets.Core.Model;
using MiniSheets.Core.Formula;

namespace MiniSheets.State;

public class SetWorkbookSpreadsheetCommand : SpreadsheetCommand
{
    private readonly SpreadsheetEngine _spreadsheetEngine;
    private Workbook _previousWorkbook;
    private Workbook _currentWorkbook;

    public SetWorkbookSpreadsheetCommand
        (SpreadsheetEngine spreadsheetEngine, Workbook workbook)
    {
        _spreadsheetEngine = spreadsheetEngine;
        _previousWorkbook = workbook;
        _currentWorkbook = workbook;
    }

    protected override SpreadsheetEvent ExecuteInner()
    {
        _previousWorkbook = _spreadsheetEngine.GetWorkbook();
        return _spreadsheetEngine.SetWorkbook(_currentWorkbook);
    }

    protected override SpreadsheetEvent UnexecuteInner()
    {
        return _spreadsheetEngine.SetWorkbook(_previousWorkbook);
    }
}
