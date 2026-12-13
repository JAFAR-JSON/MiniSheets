using MiniSheets.Core.Model;
using MiniSheets.Core.Formula;

namespace MiniSheets.State;

public class PasteCellSpreadsheetCommand : SpreadsheetCommand
{
    private readonly SpreadsheetEngine _spreadsheetEngine;
    private CellKey _sourceKey;
    private CellKey _targetKey;

    // This could be used by the clipboard structure in Manta's PR (not a separate struct yet).
    private string _targetText;
    private CellStyle _targetStyle;

    public PasteCellSpreadsheetCommand
        (SpreadsheetEngine spreadsheetEngine, CellKey sourceKey, CellKey targetKey)
    {
        _spreadsheetEngine = spreadsheetEngine;
        _sourceKey = sourceKey;
        _targetKey = targetKey;

        _targetText  = _spreadsheetEngine.GetRawCellText(_targetKey);
        _targetStyle = _spreadsheetEngine.GetCellStyle(_targetKey);
    }

    protected override SpreadsheetEvent ExecuteInner()
    {
        return _spreadsheetEngine.PasteCell(_sourceKey, _targetKey);
    }

    protected override SpreadsheetEvent UnexecuteInner()
    {
        return _spreadsheetEngine.SetCellStyleAndText(_targetKey, _targetStyle, _targetText);
    }
}
