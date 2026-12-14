using MiniSheets.Core.Model;
using MiniSheets.Core.Format;
using MiniSheets.State;

namespace MiniSheets.Core.Formula;

/// <summary>
/// Primary class/module of the Core package (according to section 6.2).
/// Connects all the classes of this part of the code.<br/>
/// It's responsible for directly controlling the workbook
/// (it owns workbook through owning workbook controller)
/// and the locale
/// (this part of the specification is not as well followed, since the locale is injected).
/// </summary>
public class SpreadsheetEngine
{
    private Workbook _workbook;
    private readonly LocaleSettings _localeSettings;
    private readonly ReferenceRewriter _referenceRewriter;
    private readonly Lexer _lexer;
    private readonly FormulaParser _formulaParser;
    private readonly WorkbookController _workbookController;
    private readonly Recalculator _recalculator;
    private readonly StyleManager _styleManager;
    private readonly Evaluator _evaluator;
    private readonly ValueParser _valueParser;
    private readonly ValueFormatter _valueFormatter;
    private readonly Parser _parser;

    public SpreadsheetEngine(Workbook workbook, LocaleSettings localeSettings)
    {
        _workbook = workbook;
        _localeSettings = localeSettings;
        _referenceRewriter = new ReferenceRewriter();
        _lexer = new Lexer();
        _formulaParser = new FormulaParser(_lexer);
        _workbookController = new WorkbookController(_workbook);
        _recalculator = new Recalculator(_workbookController);
        _styleManager = new StyleManager(_workbookController);
        _valueParser = new ValueParser(_localeSettings, _styleManager);
        _parser = new Parser(_formulaParser, _valueParser, _styleManager);
        _evaluator = new Evaluator(_workbookController, _valueParser);
        _valueFormatter = new ValueFormatter(_styleManager, _localeSettings);

        _workbookController.AddSubscriber(_recalculator);

        SetWorkbook(_workbook);
    }

    public SpreadsheetEvent.CellsChanged SetWorkbook(Workbook workbook)
    {
        _workbook = workbook;
        _workbookController.SetWorkbook(_workbook);

        Sheet sheet = _workbook.Sheet;

        foreach (var cellKpv in sheet.Cells)
        {
            Cell cell = cellKpv.Value;
            cell.Ast = _parser.Parse(cell.Raw, ref cell.StyleId);
        }

        RecalculationInfo recalculationInfo = _recalculator.CalculateSheet();

        List<CellKey> cellKeys = CalculateCells(recalculationInfo);

        return new SpreadsheetEvent.CellsChanged(cellKeys);
    }
    
    /// <summary>
    /// TODO: List<CellKey> shoould return a list of all changed CellKey.
    /// Currently, it returns EVERY cell. Though if that is fixed, keep in mind that the
    /// Function Registry function TODAY() will stop working properly.
    /// </summary>
    public SpreadsheetEvent.CellsChanged SetCellText(CellKey cellKey, string text)
    {
        Sheet sheet = _workbook.Sheet;
        Cell cell = sheet.GetCell(cellKey);

        cell.Raw = text;
        cell.Ast = _parser.Parse(cell.Raw, ref cell.StyleId);
        // Console.WriteLine($"DEBUG: SetCellText(column: {cellKey.Column}, row: {cellKey.Row}, raw: \"{cell.Raw}\", ast: {cell.Ast})");

        RecalculationInfo recalculationInfo = _recalculator.CalculateCell(cellKey);

        List<CellKey> cellKeys = CalculateCells(recalculationInfo);

        return new SpreadsheetEvent.CellsChanged(cellKeys);
    }

    /// <summary>
    /// Responsible for the actual calculation part,
    /// which involves taking RecalculationInfo and evaluating using the Evaluator. <br/>
    ///
    /// NOTE: All cells must have assigned Asts,
    /// otherwise they will have the "CellValue.Empty()" value.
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
                recalculatedCell.Ast =
                    _parser.Parse(recalculatedCell.Raw, ref recalculatedCell.StyleId);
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
        return SetCellText(cellKey, cell.Raw); 
    }

    public SpreadsheetEvent.CellsChanged SetCellStyleAndText(CellKey cellKey, CellStyle style, string text)
    {
        Cell cell = _workbook.GetCell(cellKey);

        cell.StyleId = _styleManager.SetStyle(style);
        return SetCellText(cellKey, text); 
    }

    /// <summary>
    /// Sets the target cell to the value of the source cell.
    /// All cells that refer to source begin referring to target.
    /// Cells that the shifted cell refers to are shifted the same amount,
    /// as the source cell itself was shifted.
    /// </summary>
    public SpreadsheetEvent.CellsChanged PasteCell(CellKey sourceKey, CellKey targetKey)
    {
        Cell sourceCell = _workbook.GetCell(sourceKey);
        if (sourceCell.Ast is AstNode sourceAst)
        {
            int columnsRight = targetKey.Column - sourceKey.Column;
            int rowsDown     = targetKey.Row - sourceKey.Row;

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

    /// <summary>
    /// Sets the target cell to the value of the source cell,
    /// then sets the source cell to it's default value.
    /// All cells that refer to source begin referring to target.
    /// </summary>
    public SpreadsheetEvent.Sequence MoveCell(CellKey sourceKey, CellKey targetKey)
    {
        List<SpreadsheetEvent> events = new();

        events.Add(SetCellStyleAndText
            (targetKey, GetCellStyle(sourceKey), GetRawCellText(sourceKey)));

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

        events.Add(SetCellStyleAndText
            (sourceKey, _styleManager.GetStyle(0), "")); // Not sure how the source cell is supposed to change.

        return new SpreadsheetEvent.Sequence(events);
    }

    /// <summary>
    /// NOTE: The workbook that is returned by this function should not be directly manipulated.
    /// It should only be used in for reading the Workbook's information and serializing it.
    /// </summary>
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
        int styleId = 0;
        if (_workbook.GetCell(cellKey) is Cell cell)
            styleId = cell.StyleId;

        return _styleManager.GetStyle(styleId);
    }
}
