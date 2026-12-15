using MiniSheets.Core.Formula;
using MiniSheets.Core.Model;

namespace MiniSheets.State;

/// <summary>
/// Wrapper to SpreadsheetEngine, and the intended way for the UI to interact with it.
/// Implements the Command design pattern for undo/redo behaviour,
/// and the Subscriber/Publisher pattern for publishing the results of said operations.<br/>
/// The sequence of events looks like this:
/// <list type="bullet">
///     <item> Specific WorkbookStore function is called. </item>
///     <item> A command is created to represent the aforementioned operation </item>
///     <item> The execution of the instruction is delegated to CommandHistory. </item>
///     <item> Once execution is complete, an event is returned, which is then used to notify subscribers. </item>
/// </list>
/// </summary>
public class WorkbookStore : ISpreadsheetEventPublisher
{
    private readonly SpreadsheetEngine _spreadsheetEngine;
    private readonly SpreadsheetCommandHistory _commandHistory = new();

    private readonly List<ISpreadsheetEventSubscriber> _subscribers = new();

    public WorkbookStore(SpreadsheetEngine spreadsheetEngine)
    {
        _spreadsheetEngine = spreadsheetEngine;
    }

    public void AddSubscriber(ISpreadsheetEventSubscriber subscriber)
    {
        _subscribers.Add(subscriber);
    }

    public void RemoveSubscriber(ISpreadsheetEventSubscriber subscriber)
    {
        if (!_subscribers.Remove(subscriber))
        {
            throw new ArgumentException("No such subscriber exists.");
        }
    }

    public void NotifySubscribers(SpreadsheetEvent e)
    {
        foreach (var subscriber in _subscribers)
        {
            subscriber.Update(e);
        }
    }

    public void Undo()
    {
        try
        {
            var spreadsheetEvent = _commandHistory.Undo();
            if (spreadsheetEvent != null)
                NotifySubscribers(spreadsheetEvent);
        }
        catch (IndexOutOfRangeException) { }
    }

    public void Redo()
    {
        try
        {
            var spreadsheetEvent = _commandHistory.Redo();
            if (spreadsheetEvent != null)
                NotifySubscribers(spreadsheetEvent);
        }
        catch (IndexOutOfRangeException) { }
    }

    public bool CanUndo => _commandHistory.CanUndo;
    public bool CanRedo => _commandHistory.CanRedo;

    public void SetWorkbook(Workbook workbook)
    {
        var command =
            new SetWorkbookSpreadsheetCommand(_spreadsheetEngine, workbook);
        NotifySubscribers(_commandHistory.Do(command));
        _commandHistory.DeleteHistory();
    }

    public void SetWorkbookUndoable(Workbook workbook)
    {
        var command =
            new SetWorkbookSpreadsheetCommand(_spreadsheetEngine, workbook);
        NotifySubscribers(_commandHistory.Do(command));
    }

    public void SetCellText(CellKey cellKey, string text)
    {
        var command =
            new SetCellTextSpreadsheetCommand(_spreadsheetEngine, cellKey, text);
        NotifySubscribers(_commandHistory.Do(command));
    }

    public void SetCellStyle(CellKey cellKey, CellStyle style)
    {
        var command =
            new SetCellStyleSpreadsheetCommand(_spreadsheetEngine, cellKey, style);
        NotifySubscribers(_commandHistory.Do(command));
    }

    public void PasteCell(CellKey sourceKey, CellKey targetKey)
    {
        var command =
            new PasteCellSpreadsheetCommand(_spreadsheetEngine, sourceKey, targetKey);
        NotifySubscribers(_commandHistory.Do(command));
    }

    public void MoveCell(CellKey sourceKey, CellKey targetKey)
    {
        var command =
            new MoveCellSpreadsheetCommand(_spreadsheetEngine, sourceKey, targetKey);
        NotifySubscribers(_commandHistory.Do(command));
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

    public CellStyle GetCellStyle(CellKey cellKey)
    {
        return _spreadsheetEngine.GetCellStyle(cellKey);
    }

    public Workbook GetWorkbook()
    {
        return _spreadsheetEngine.GetWorkbook();
    }
}
