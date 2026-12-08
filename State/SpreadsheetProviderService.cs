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

    public string GetFormattedCellText(CellKey cellValue)
    {
        return _spreadsheetEngine.GetFormattedCellText(cellValue);
    }

    public string GetRawCellText(CellKey cellValue)
    {
        return _spreadsheetEngine.GetRawCellText(cellValue);
    }

    public void SetCellText(CellKey cellKey, string text)
    {
        var command =
            new SetCellTextSpreadsheetCommand(_spreadsheetEngine, cellKey, text);
        _commandHistory.Do(command);
    }

    public void SetCellStyle(CellKey cellKey, CellStyle style)
    {
        var command =
            new SetCellStyleSpreadsheetCommand(_spreadsheetEngine, cellKey, style);
        _commandHistory.Do(command);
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
        try
        {
            _commandHistory.Redo();
        }
        catch (ArgumentOutOfRangeException) { }
    }

    public List<CellKey> GetDirtyCellsDestructive()
        => _spreadsheetEngine.GetDirtyCellsDestructive();

    public CellStyle? GetCellStyle(CellKey cellKey)
    {
        return _spreadsheetEngine.GetCellStyle(cellKey);
    }
}
