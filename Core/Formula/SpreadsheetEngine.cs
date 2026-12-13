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

    public SpreadsheetEvent SetWorkbook(Workbook workbook)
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
    public SpreadsheetEvent SetCellText(CellKey cellKey, string text)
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

    public SpreadsheetEvent SetCellStyle(CellKey cellKey, CellStyle style)
    {
        Cell cell = _workbook.GetCell(cellKey);

        cell.StyleId = _styleManager.SetStyle(style);
        return SetCellText(cellKey, cell.Raw); // Not entirely sure if this is necessary.
                                               // If it is, although inefficient,
                                               // this is the simplest way of doing this.
    }

    public Workbook GetWorkbook()
        => _workbook;

    public string MoveReferences(CellKey sourceCell, CellKey targetCell, string rawInput)
    {
        if (!rawInput.StartsWith("="))
            return rawInput;

        AstNode? sourceAst = _workbook.GetCell(sourceCell).Ast;

        if (sourceAst == null)
            return rawInput;

        int columnsRight = targetCell.Column - sourceCell.Column;
        int rowsDown = targetCell.Row - sourceCell.Row;

        AstNode updatedAst = _referenceRewriter.MoveReferences(sourceAst, columnsRight, rowsDown);

        return ToRawInput(updatedAst);
    }

    public AstNode MoveReferences(AstNode ast, int columnsRight, int rowsDown)
        => _referenceRewriter.MoveReferences(ast, columnsRight, rowsDown);

    public AstNode ReplaceReferences(AstNode ast, CellKey sourceCell, CellKey targetCell)
        => _referenceRewriter.ReplaceReferences(ast, sourceCell.Column, sourceCell.Row, targetCell.Column, targetCell.Row);

    public string ToRawInput(AstNode ast)
        => _referenceRewriter.ToRawInput(ast);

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
