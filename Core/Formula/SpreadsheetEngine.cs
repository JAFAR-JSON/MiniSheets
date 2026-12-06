using System.Diagnostics;
using MiniSheets.Shared;
using MiniSheets.Core.Model;
using MiniSheets.Core.Format;
using System.Globalization;

namespace MiniSheets.Core.Formula;

// TODO: Implement Cell ranges.
public class SpreadsheetEngine
{
    private readonly Workbook _workbook;
    private readonly Recalculator _recalculator;
    private readonly StyleManager _styleManager;
    private readonly Evaluator _evaluator;
    private readonly Parser _parser;
    private readonly LocaleSettings _localeSettings;
    private readonly ValueParser _valueParser;
    private readonly ValueFormatter _valueFormatter;

    public LocaleSettings LocaleSettings => _localeSettings;

    public SpreadsheetEngine(Workbook workbook)
    {
        _workbook = workbook;
        _recalculator = new Recalculator(_workbook);
        _styleManager = new StyleManager(_workbook);
        _evaluator = new Evaluator(_workbook, _styleManager);
        _parser = new Parser();

        // Get current locale
        CultureInfo currentCulture = Thread.CurrentThread.CurrentCulture;
        var locale = currentCulture.Name switch
        {
            "lt-LT" => LocaleType.LT_LT,
            _ => LocaleType.EN_US
        };
        Console.WriteLine($"DEBUG: CurrentCulture: {currentCulture.Name}, Locale: {locale}");
        _localeSettings = new LocaleSettings(locale);
        _valueParser = new ValueParser(_parser, _localeSettings, _styleManager);
        _valueFormatter = new ValueFormatter(_styleManager, _localeSettings);

        // Calculate paths for all of that.
        Sheet sheet = _workbook.Sheet;

        // Parse workbook.
        foreach (var cellKpv in sheet.Cells)
        {
            Cell cell = cellKpv.Value;
            cell.Ast = _valueParser.Parse(cell);
        }

        // Evaluate every dependency in order.
        List<CellKey> cellKeys = _recalculator.CalculateSheet();
        foreach (CellKey cellKey in cellKeys)
        {
            Cell cell  = sheet.GetCell(cellKey);
            if (cell.Ast is null)
            {
                throw new UnreachableException();
            }
            cell.Value = _evaluator.Evaluate(cell.Ast);
        }
    }

    /// <summary>
    /// TODO: List<CellKey> shoould return a list of all changed CellKey.
    /// Currently, it returns EVERY cell.
    /// </summary>
    public List<CellKey> SetCellText(CellKey cellKey, string text)
    {
        //Console.WriteLine($"DEBUG: SetCellText(column: {cellKey.Column}, row: {cellKey.Row})");
        //Console.WriteLine($"DEBUG: SetCellText(text: \"{text}\")");
        Sheet sheet = _workbook.Sheet;
        Cell cell = sheet.GetCell(cellKey);

        cell.Raw = text;
        cell.Ast = _valueParser.Parse(cell);
        Console.WriteLine($"DEBUG: SetCellText({cell.Raw}, {cell.Ast})");

        // Evaluate every dependency in order.
        RecalculationInfo recalculationInfo = _recalculator.RecalculateCell(cellKey);
        List<CellKey> cellKeys = recalculationInfo.SortedEvaluationOrder;

        //Console.WriteLine($"DEBUG: SetCellText.Circular(dependencyCount: {recalculationInfo.Circular.Count})");
        foreach (var c in recalculationInfo.Circular)
        {
            cell.Value = new CellValue.Error("#CIRC!");
            //Console.WriteLine($"DEBUG: SetCellText.CircularKey(column: {c.Column}, row: {c.Row})");
        }

        //Console.WriteLine($"DEBUG: SetCellText.BeforeLoop(dependencyCount: {cellKeys.Count}, raw: {cell.Raw}, ast: {cell.Ast})");
        foreach (var c in cellKeys)
        {
            //Console.WriteLine($"DEBUG: SetCellText.KeyInCellKeys(column: {c.Column}, row: {c.Row})");
        }

        foreach (CellKey recalculatedCellKey in cellKeys)
        {
            //Console.WriteLine($"DEBUG: SetCellText.RecalculatedKey(column: {recalculatedCellKey.Column}, row: {recalculatedCellKey.Row});");
            Cell recalculatedCell = sheet.GetCell(recalculatedCellKey);
            if (recalculatedCell.Ast is null)
            {
                recalculatedCell.Raw = "";
                recalculatedCell.Ast = _valueParser.Parse(recalculatedCell);
                // throw new UnreachableException();
            }
            //Console.WriteLine($"DEBUG: SetCellText.Ast({recalculatedCell.Ast})");
            recalculatedCell.Value = _evaluator.Evaluate(recalculatedCell.Ast);
            //Console.WriteLine($"DEBUG: SetCellText.Value({recalculatedCell.Value})");
        }

        return cellKeys;
    }

    public void SetRawCellText(CellKey cellKey, string text)
    {
        Sheet sheet = _workbook.Sheet;
        Cell cell = sheet.GetCell(cellKey);

        cell.Raw = text;
    }
    
    public CellValue GetCellValue(CellKey cellKey)
    {
        Sheet sheet = _workbook.Sheet;
        Cell cell = sheet.GetCell(cellKey);

        return cell.Value;
    }

    public string GetFormattedCellText(CellKey cellKey)
    {
        Sheet sheet = _workbook.Sheet;
        Cell cell = sheet.GetCell(cellKey);

        return _valueFormatter.Format(cell);
    }

    public string GetRawCellText(CellKey cellKey)
    {
        Sheet sheet = _workbook.Sheet;
        Cell cell = sheet.GetCell(cellKey);

        return cell.Raw;
    }
}
