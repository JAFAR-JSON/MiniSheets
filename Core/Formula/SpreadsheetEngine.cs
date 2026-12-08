using MiniSheets.Core.Model;
using MiniSheets.Core.Format;

namespace MiniSheets.Core.Formula;

// TODO: Implement Cell ranges.
public class SpreadsheetEngine
{
    private Workbook _workbook;
    private readonly WorkbookController _workbookController;
    private readonly Recalculator _recalculator;
    private readonly StyleManager _styleManager;
    private readonly Evaluator _evaluator;
    private readonly Parser _parser;
    private readonly LocaleSettings _localeSettings;
    private readonly ValueParser _valueParser;
    private readonly ValueFormatter _valueFormatter;

    // Non-dependencies
    private List<CellKey> _dirtyCells = new();

    public SpreadsheetEngine(Workbook workbook, LocaleSettings localeSettings)
    {
        _workbook = workbook;
        _workbookController = new WorkbookController(_workbook);
        _recalculator = new Recalculator(_workbookController);
        _styleManager = new StyleManager(_workbookController);
        _evaluator = new Evaluator(_workbookController, _styleManager);
        _parser = new Parser();
        _localeSettings = localeSettings;
        _valueParser = new ValueParser(_parser, _localeSettings, _styleManager);
        _valueFormatter = new ValueFormatter(_styleManager, _localeSettings);

        _workbookController.AddSubscriber(_recalculator);

        SetWorkbook(_workbook);
    }

    public void SetWorkbook(Workbook workbook)
    {
        _workbook = workbook;
        _workbookController.SetWorkbook(_workbook);

        _dirtyCells = new();

        // Calculate paths for all of that.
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

        _dirtyCells.AddRange(cellKeys);
    }

    /// <summary>
    /// Sets the text of the specified cell to the given text.
    /// Cells recalculated using this function can be gotten with GetDirtyCellsDestructive.
    ///
    /// TODO: List<CellKey> shoould return a list of all changed CellKey.
    /// Currently, it returns EVERY cell.
    /// </summary>
    public void SetCellText(CellKey cellKey, string text)
    {
        // Console.WriteLine($"DEBUG: SetCellText(column: {cellKey.Column}, row: {cellKey.Row})");
        // Console.WriteLine($"DEBUG: SetCellText(text: \"{text}\")");
        Sheet sheet = _workbook.Sheet;
        Cell cell = sheet.GetCell(cellKey);

        cell.Raw = text;
        cell.Ast = _valueParser.Parse(cell);
        Console.WriteLine($"DEBUG: SetCellText({cell.Raw}, {cell.Ast})");

        // Evaluate every dependency in order.
        RecalculationInfo recalculationInfo = _recalculator.CalculateCell(cellKey);

        List<CellKey> cellKeys = CalculateCells(recalculationInfo);

        _dirtyCells.AddRange
            (cellKeys.Where
                (k1 => !_dirtyCells.Exists(k2 => k1.Equals(k2))));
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
            cell.Value = new CellValue.Error("#CIRC!");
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

    /// <summary>
    /// Calling this function resets the event queue.
    /// </summary>
    public List<CellKey> GetDirtyCellsDestructive()
    {
        var dirtyCells = _dirtyCells;
        _dirtyCells = new();
        return dirtyCells;
    }

    public bool HasPendingEvents()
        => _dirtyCells.Count > 0;

    public CellStyle? GetCellStyle(CellKey cellKey)
    {
        if (_workbook.GetCell(cellKey) is not Cell cell)
            return null;

        return _styleManager.GetStyle(cell.StyleId);
    }

    public void SetCellStyle(CellKey cellKey, CellStyle style)
    {
        int styleId;

        if (_styleManager.FindStyle(style) is {} foundStyleId)
        {
            styleId = foundStyleId;
        }
        else
        {
            styleId = _styleManager.AddStyle(style);
        }

        _workbook.GetCell(cellKey).StyleId = styleId;

        _dirtyCells.Add(cellKey);
    }
}
