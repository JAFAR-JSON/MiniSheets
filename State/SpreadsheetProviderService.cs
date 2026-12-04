using MiniSheets.Core.Formula;
using MiniSheets.Core.Model;

namespace MiniSheets.State;

// Class that connects the GUI with the SpeadsheetEngine logic
public class SpreadsheetProviderService
{
    private readonly SpreadsheetEngine _spreadsheetEngine;

    public SpreadsheetProviderService(SpreadsheetEngine spreadsheetEngine)
    {
        _spreadsheetEngine = spreadsheetEngine;
    }

    public CellValue GetCellValue(CellKey cellKey)
    {
        return _spreadsheetEngine.GetCellValue(cellKey);
    }

    public string GetFormattedCellValue(CellKey cellValue)
    {
        return _spreadsheetEngine.GetFormattedCellText(cellValue);
    }

    public string GetRawCellValue(CellKey cellValue)
    {
        return _spreadsheetEngine.GetRawCellText(cellValue);
    }

    public List<CellKey> SetCellValue(CellKey cellKey, string value)
    {
        return _spreadsheetEngine.SetCellText(cellKey, value);
    }

    public void SetRawCellValue(CellKey cellKey, string value)
    {
        _spreadsheetEngine.SetRawCellText(cellKey, value);
    }
}
