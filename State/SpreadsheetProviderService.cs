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

    public string GetFormattedCellText(CellKey cellValue)
    {
        return _spreadsheetEngine.GetFormattedCellText(cellValue);
    }

    public string GetRawCellText(CellKey cellValue)
    {
        return _spreadsheetEngine.GetRawCellText(cellValue);
    }

    public List<CellKey> SetCellText(CellKey cellKey, string text)
    {
        return _spreadsheetEngine.SetCellText(cellKey, text);
    }

    public CellStyle? GetCellStyle(CellKey cellKey)
    {
        return _spreadsheetEngine.GetCellStyle(cellKey);
    }

    public void SetCellStyle(CellKey cellKey, CellStyle style)
    {
        _spreadsheetEngine.SetCellStyle(cellKey, style);
    }
}
