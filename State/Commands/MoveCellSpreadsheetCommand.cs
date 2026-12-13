using MiniSheets.Core.Model;
using MiniSheets.Core.Formula;

namespace MiniSheets.State;

public class MoveCellSpreadsheetCommand : SpreadsheetCommand
{
    private readonly SpreadsheetEngine _spreadsheetEngine;
    private CellKey _sourceKey;
    private CellKey _targetKey;

    public MoveCellSpreadsheetCommand
        (SpreadsheetEngine spreadsheetEngine, CellKey sourceKey, CellKey targetKey)
    {
        _spreadsheetEngine = spreadsheetEngine;
        _sourceKey = sourceKey;
        _targetKey = targetKey;
    }

    protected override SpreadsheetEvent ExecuteInner()
    {
        return _spreadsheetEngine.MoveCell(_sourceKey, _targetKey);
    }

    protected override SpreadsheetEvent UnexecuteInner()
    {
        return _spreadsheetEngine.MoveCell(_targetKey, _sourceKey);
    }
}
