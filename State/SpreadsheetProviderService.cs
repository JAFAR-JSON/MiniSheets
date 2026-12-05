using MiniSheets.Core.Formula;
using MiniSheets.Core.Model;

namespace MiniSheets.State;

// Class that connects the GUI with the SpeadsheetEngine logic
public class SpreadsheetProviderService
{
    private readonly SpreadsheetEngine _spreadsheetEngine;
    private readonly SpreadsheetCommandHistory _commandHistory = new();

    public SpreadsheetProviderService(SpreadsheetEngine spreadsheetEngine)
    {
        _spreadsheetEngine = spreadsheetEngine;
    }

    public CellValue GetCellValue(CellKey cellKey)
    {
        return _spreadsheetEngine.GetCellValue(cellKey);
    }

    public string GetFormattedCellValue(CellKey cellValue)
    {
        return _spreadsheetEngine.GetFormattedCellText(cellValue);
    }

    public string GetRawCellValue(CellKey cellValue)
    {
        return _spreadsheetEngine.GetRawCellText(cellValue);
    }

    public List<CellKey> SetCellValue(CellKey cellKey, string value)
    {
        var command = new SetCellSpreadsheetCommand(_spreadsheetEngine, cellKey, value);
        _commandHistory.Do(command);
        return _spreadsheetEngine.GetPendingChanges();
    }

    public void Undo()
    {
        try
        {
            _commandHistory.Undo();
        }
        catch (ArgumentOutOfRangeException) { }
    }

    public void Redo()
    {
    }
}
