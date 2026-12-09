using MiniSheets.Core.Model;
using MiniSheets.Core.Formula;

namespace MiniSheets.State;

public class ImportCsvFileSpreadsheetCommand : SpreadsheetCommand
{
    private readonly SpreadsheetEngine _spreadsheetEngine;
    private readonly List<List<string>> _csvValues;
    private readonly int _rowCount;
    private readonly int _columnCount;
    private readonly int _maxCellLength;
    private Dictionary<CellKey, string>? _previousCellTexts;

    public ImportCsvFileSpreadsheetCommand(
        SpreadsheetEngine spreadsheetEngine,
        List<List<string>> csvValues,
        int rowCount,
        int columnCount,
        int maxCellLength)
    {
        _spreadsheetEngine = spreadsheetEngine;
        _csvValues = csvValues;
        _rowCount = rowCount;
        _columnCount = columnCount;
        _maxCellLength = maxCellLength;
    }

    protected override SpreadsheetEvent ExecuteInner()
    {
        _previousCellTexts ??= _spreadsheetEngine.GetAllCellTexts();
        return _spreadsheetEngine.ImportCsvFile(
            _csvValues,
            _rowCount,
            _columnCount,
            _maxCellLength);
    }

    protected override SpreadsheetEvent UnexecuteInner()
    {
        if (_previousCellTexts is null)
            throw new InvalidOperationException("The import command has not been executed.");

        return _spreadsheetEngine.RestoreCellTexts(_previousCellTexts);
    }
}
