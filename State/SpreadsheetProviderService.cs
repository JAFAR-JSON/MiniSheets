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

    public List<CellKey> SetCellText(CellKey cellKey, string text)
    {
        var command =
            new SetCellSpreadsheetCommand(_spreadsheetEngine, cellKey, text);
        _commandHistory.Do(command);

        List<List<CellKey>> listOfLists = new();
        foreach (var e in _spreadsheetEngine.GetEventQueueDestructive())
        {
            if (e is SpreadsheetEvent.CellsChanged eChanged)
            {
                listOfLists.AddRange(eChanged.CellKeys);
            }
        }

        return listOfLists.SelectMany(ls => ls).ToList();
    }

    public Queue<SpreadsheetEvent> Undo()
    {
        try
        {
            _commandHistory.Undo();
            return _spreadsheetEngine.GetEventQueueDestructive();
        }
        catch (ArgumentOutOfRangeException) { return new Queue<SpreadsheetEvent>(); }
    }

    public Queue<SpreadsheetEvent> Redo()
    {
        try
        {
            _commandHistory.Redo();
            return _spreadsheetEngine.GetEventQueueDestructive();
        }
        catch (ArgumentOutOfRangeException) { return new Queue<SpreadsheetEvent>(); }
    }
}
