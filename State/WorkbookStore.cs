using MiniSheets.Core.Formula;
using MiniSheets.Core.Model;

namespace MiniSheets.State;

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

    public void SetWorkbook(Workbook workbook)
    {
        var command =
            new SetWorkbookSpreadsheetCommand(_spreadsheetEngine, workbook);
        NotifySubscribers(_commandHistory.Do(command));
        _commandHistory.DeleteHistory();
    }

    public void SetCsvWorkbook(Workbook workbook)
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

    // public void SetCellContents(
    //     Dictionary<CellKey, CellContent> contents)
    // {
    //     var command =
    //         new SetCellContentsSpreadsheetCommand(
    //             _spreadsheetEngine,
    //             contents);
    //     NotifySubscribers(_commandHistory.Do(command));
    // }

    public void PasteCellContents(CellContent contents)
    {
        var command =
            new PasteCellContentsSpreadsheetCommand(
                _spreadsheetEngine,
                contents);
        NotifySubscribers(_commandHistory.Do(command));
    }

    // public void PasteCellContents(CellKey targetCell, string rawInput, CellKey? sourceCell, CellStyle? style)
    // {
    //     if (rawInput.StartsWith("=") && sourceCell is CellKey source)
    //     {
    //         Workbook workbook = GetWorkbook();
    //         AstNode? sourceCellAst = workbook.GetCell(source).Ast;
    //         if (sourceCellAst != null)
    //         {
    //             int columnsRight = targetCell.Column - source.Column;
    //             int rowsDown = targetCell.Row - source.Row;

    //             AstNode updatedAst = _spreadsheetEngine.MoveReferences(sourceCellAst, columnsRight, rowsDown);

    //             rawInput = "=" + _spreadsheetEngine.ToRawInput(updatedAst);
    //         }
    //     }

    //     var contents = new Dictionary<CellKey, CellContent>
    //     {
    //         [targetCell] = new CellContent
    //         {
    //             RawInput = rawInput,
    //             Style = style ?? GetCellStyle(targetCell) ?? new CellStyle()
    //         }
    //     };

    //     SetCellContents(contents);
    // }

    public void MoveCellContents(CellKey sourceCell, CellKey targetCell, string rawInput, CellStyle? style)
    {
        if (sourceCell.Equals(targetCell))
            return;

        var contents = new Dictionary<CellKey, CellContent>
        {
            [targetCell] = new CellContent
            {
                RawInput = rawInput,
                Style = style ?? new CellStyle()
            },
            [sourceCell] = new CellContent
            {
                RawInput = string.Empty,
                Style = new CellStyle()
            }
        };
        foreach (var cell in GetWorkbook().Sheet.Cells)
        {
            var cellKey = cell.Key;
            var cellValue = cell.Value;

            if (cellKey.Equals(sourceCell) || cellKey.Equals(targetCell))
                continue;

            if (cellValue.Ast == null)
                continue;

            if (!cellValue.Raw.StartsWith("="))
                continue;

            AstNode originalAst = cellValue.Ast;

            AstNode updatedAst = _spreadsheetEngine.ReplaceReferences(originalAst, sourceCell, targetCell);
            string oldRawInput = _spreadsheetEngine.ToRawInput(originalAst);
            string newRawInput = _spreadsheetEngine.ToRawInput(updatedAst);
            if (oldRawInput == newRawInput)
                continue;

            contents[cellKey] = new CellContent
            {
                RawInput = "=" + newRawInput,
                Style = GetCellStyle(cellKey) ?? new CellStyle()
            };
        }

        //SetCellContents(contents);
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
