using MiniSheets.Core.Model;
using MiniSheets.Core.Format;
using MiniSheets.State;

namespace MiniSheets.Core.Formula;

public class SpreadsheetEngine
{
    private Workbook _workbook;
    private readonly Parser _parser = new();
    private readonly ReferenceRewriter _referenceRewriter = new();
    private readonly LocaleSettings _localeSettings;
    private readonly WorkbookController _workbookController;
    private readonly Recalculator _recalculator;
    private readonly StyleManager _styleManager;
    private readonly Evaluator _evaluator;
    private readonly ValueParser _valueParser;
    private readonly ValueFormatter _valueFormatter;

    public SpreadsheetEngine(Workbook workbook, LocaleSettings localeSettings)
    {
        _workbook = workbook;
        _localeSettings = localeSettings;
        _workbookController = new WorkbookController(_workbook);
        _recalculator = new Recalculator(_workbookController);
        _styleManager = new StyleManager(_workbookController);
        _evaluator = new Evaluator(_workbookController, _styleManager);
        _valueParser = new ValueParser(_parser, _localeSettings, _styleManager);
        _valueFormatter = new ValueFormatter(_styleManager, _localeSettings);

        _workbookController.AddSubscriber(_recalculator);

        SetWorkbook(_workbook);
    }

    public SpreadsheetEvent.CellsChanged SetWorkbook(Workbook workbook)
    {
        _workbook = workbook;
        _workbookController.SetWorkbook(_workbook);

        Sheet sheet = _workbook.Sheet;

        // Parse workbook.
        foreach (var cellKpv in sheet.Cells)
        {
            Cell cell = cellKpv.Value;
            cell.Ast = _valueParser.Parse(cell);
        }

        // Evaluate every dependency in order.
        RecalculationInfo recalculationInfo = _recalculator.CalculateSheet();

        List<CellKey> cellKeys = CalculateCells(recalculationInfo);

        return new SpreadsheetEvent.CellsChanged(cellKeys);
    }
    
    /// <summary>
    /// Sets the text of the specified cell to the given text.
    /// Cells recalculated using this function can be gotten with GetDirtyCellsDestructive.
    ///
    /// TODO: List<CellKey> shoould return a list of all changed CellKey.
    /// Currently, it returns EVERY cell.
    /// </summary>
    public SpreadsheetEvent.CellsChanged SetCellText(CellKey cellKey, string text)
    {
        Sheet sheet = _workbook.Sheet;
        Cell cell = sheet.GetCell(cellKey);

        cell.Raw = text;
        cell.Ast = _valueParser.Parse(cell);
        Console.WriteLine($"DEBUG: SetCellText(column: {cellKey.Column}, row: {cellKey.Row}, raw: \"{cell.Raw}\", ast: {cell.Ast})");

        // Evaluate every dependency in order.
        RecalculationInfo recalculationInfo = _recalculator.CalculateCell(cellKey);

        List<CellKey> cellKeys = CalculateCells(recalculationInfo);

        return new SpreadsheetEvent.CellsChanged(cellKeys);
    }

    /// <summary>
    /// Responsible for the actual calculation part. <br/>
    ///
    /// NOTE: All cells must have assigned Asts, otherwise they will have the "CellValue.Empty()" value.
    /// </summary>
    private List<CellKey> CalculateCells(RecalculationInfo recalculationInfo)
    {
        List<CellKey> cellKeys = recalculationInfo.SortedEvaluationOrder;
        Sheet sheet = _workbook.Sheet;

        // Console.WriteLine($"DEBUG: CalculateCells.Circular(dependencyCount: {recalculationInfo.Circular.Count})");
        foreach (var cellKey in recalculationInfo.Circular)
        {
            Cell cell = _workbook.GetCell(cellKey);
            cell.Value = new CellValue.Error.Circ();
            // Console.WriteLine($"DEBUG: CalculateCells.CircularKey(column: {c.Column}, row: {c.Row})");
        }
        cellKeys.AddRange(recalculationInfo.Circular);

        // Console.WriteLine($"DEBUG: CalculateCell.BeforeLoop(dependencyCount: {cellKeys.Count}, raw: {cell.Raw}, ast: {cell.Ast})");
        // foreach (var c in cellKeys)
        // {
        //     Console.WriteLine($"DEBUG: CalculateCell.KeyInCellKeys(column: {c.Column}, row: {c.Row})");
        // }

        foreach (CellKey recalculatedCellKey in cellKeys)
        {
            // Console.WriteLine($"DEBUG: CalculateCells.RecalculatedKey(column: {recalculatedCellKey.Column}, row: {recalculatedCellKey.Row});");
            Cell recalculatedCell = sheet.GetCell(recalculatedCellKey);
            if (recalculatedCell.Ast is null)
            {
                recalculatedCell.Raw = "";
                recalculatedCell.Ast = _valueParser.Parse(recalculatedCell);
            }
            // Console.WriteLine($"DEBUG: CalculateCells.Ast({recalculatedCell.Ast})");
            recalculatedCell.Value = _evaluator.Evaluate(recalculatedCell.Ast);
            // Console.WriteLine($"DEBUG: CalculateCell.Value({recalculatedCell.Value})");
        }

        return cellKeys;
    }

    public SpreadsheetEvent.CellsChanged SetCellStyle(CellKey cellKey, CellStyle style)
    {
        Cell cell = _workbook.GetCell(cellKey);

        cell.StyleId = _styleManager.SetStyle(style);
        return SetCellText(cellKey, cell.Raw); // Not entirely sure if this is necessary.
                                               // If it is, although inefficient,
                                               // this is the simplest way of doing this.
    }

    public SpreadsheetEvent.CellsChanged SetCellStyleAndText(CellKey cellKey, CellStyle style, string text)
    {
        Cell cell = _workbook.GetCell(cellKey);

        cell.StyleId = _styleManager.SetStyle(style);
        return SetCellText(cellKey, text); // Not entirely sure if this is necessary.
                                           // If it is, although inefficient,
                                           // this is the simplest way of doing this.
    }

    public SpreadsheetEvent.CellsChanged PasteCellContents(CellKey sourceKey, CellKey targetKey)
    {
        Cell sourceCell = _workbook.GetCell(sourceKey);
        if (sourceCell.Ast is AstNode sourceAst)
        {
            int columnsRight = targetKey.Column - sourceKey.Column;
            int rowsDown     = targetKey.Column - sourceKey.Column;

            if (_referenceRewriter.MoveReferences(sourceCell, columnsRight, rowsDown) is not string replaced)
                replaced = new AstNode.Primary.Error.Ref().ToText();

            return SetCellStyleAndText
                (targetKey, _styleManager.GetStyle(sourceCell.StyleId), replaced);
        }
        else
        {
            return SetCellStyleAndText
                (targetKey, _styleManager.GetStyle(0), "");
        }
    }

    public SpreadsheetEvent.Sequence MoveCellContents(CellKey sourceKey, CellKey targetKey)
    {
        List<SpreadsheetEvent> events = new();

        foreach (var kvp in _workbook.Sheet.Cells)
        {
            var cell    = kvp.Value;
            var cellKey = kvp.Key;

            if (cellKey.Equals(sourceKey) || cellKey.Equals(targetKey))
                continue;

            if (cell.Ast is not AstNode ast)
                continue;

            // I don't think this is strictly necessary, but it's good for performance (maybe)
            if (!cell.Raw.StartsWith("="))
                continue;

            if (_referenceRewriter.ReplaceReferences(cell, sourceKey, targetKey) is not string replaced)
                replaced = new AstNode.Primary.Error.Ref().ToText();

            if (replaced.Equals(cell.Raw))
                continue;

            events.Add(SetCellText(cellKey, replaced));
        }

        ;
        events.Add(SetCellStyleAndText
            (targetKey, GetCellStyle(sourceKey), GetRawCellText(sourceKey)));

        events.Add(SetCellStyleAndText
            (sourceKey, _styleManager.GetStyle(0), "")); // Not sure how the source cell is supposed to change.

        return new SpreadsheetEvent.Sequence(events);
    }

    public Workbook GetWorkbook()
        => _workbook;

    public CellValue GetCellValue(CellKey cellKey)
    {
        Sheet sheet = _workbook.Sheet;
        Cell cell = sheet.GetCell(cellKey);

        return cell.Value;
    }

    public string GetFormattedCellText(CellKey cellKey)
        => _valueFormatter.Format(_workbook.GetCell(cellKey));

    public string GetRawCellText(CellKey cellKey)
        => _workbook.GetCell(cellKey).Raw;

    public CellStyle GetCellStyle(CellKey cellKey)
    {
        if (_workbook.GetCell(cellKey) is not Cell cell)
        {
            throw new ArgumentException("Given cellKey is not a valid cell identifier.");
        }

        return _styleManager.GetStyle(cell.StyleId);
    }
}
