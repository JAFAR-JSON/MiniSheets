using MiniSheets.Core.Formula;
using MiniSheets.Core.Model;

namespace MiniSheets.State;

public class PasteCellContentsSpreadsheetCommand : SpreadsheetCommand
{
    private readonly SpreadsheetEngine _spreadsheetEngine;
    private readonly CellContent _currentContents;
    private CellContent? _previousContents;

    public PasteCellContentsSpreadsheetCommand(SpreadsheetEngine spreadsheetEngine, CellContent contents)
    {
        _spreadsheetEngine = spreadsheetEngine;
        _currentContents = contents;
    }

    protected override SpreadsheetEvent ExecuteInner()
    {
        CellKey targetCell = _currentContents.TargetCell;

        _previousContents = new CellContent
        {
            TargetCell = targetCell,
            RawInput = _spreadsheetEngine.GetRawCellText(targetCell),
            Style = _spreadsheetEngine.GetCellStyle(targetCell)
        };

        //string rawInput = MoveCellReferences(_currentContents.RawInput, _currentContents.SourceCell ?? targetCell, targetCell);

        string rawInput = _spreadsheetEngine.MoveReferences(_currentContents.SourceCell ?? targetCell, targetCell, _currentContents.RawInput);

        return SetContents(rawInput, _currentContents.Style);
    }

    protected override SpreadsheetEvent UnexecuteInner()
    {
        return SetContents(_previousContents!.RawInput, _previousContents.Style);
    }

    // private string MoveCellReferences(string rawInput, CellKey sourceCell, CellKey targetCell)
    // {
    //     if (!rawInput.StartsWith("="))
    //         return rawInput;

    //     AstNode? sourceAst = _spreadsheetEngine.GetWorkbook().GetCell(sourceCell).Ast; // Maybe create an ast getter?

    //     if (sourceAst == null)
    //         return rawInput;

    //     int columnsRight = targetCell.Column - sourceCell.Column;
    //     int rowsDown = targetCell.Row - sourceCell.Row;

    //     AstNode updatedAst = _spreadsheetEngine.MoveReferences(sourceAst, columnsRight, rowsDown);

    //     var updatedRawInput = _spreadsheetEngine.ToRawInput(updatedAst);
    //     // TODO: fix the equals setting
    //     return "=" + updatedRawInput;
    // }

    private SpreadsheetEvent SetContents(string rawInput, CellStyle? style)
    {
        // Probably best to create a new method in SpreadsheetEngine to set both text and cell style
        _spreadsheetEngine.SetCellText(_currentContents.TargetCell, rawInput);
        return _spreadsheetEngine.SetCellStyle(_currentContents.TargetCell, style ?? new CellStyle());
    }
}