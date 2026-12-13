using MiniSheets.Core.Formula;
using MiniSheets.Core.Model;

namespace MiniSheets.State;

public class SetCellContentsSpreadsheetCommand : SpreadsheetCommand
{
    private readonly SpreadsheetEngine _spreadsheetEngine;
    private readonly Dictionary<CellKey, CellContent> _currentContents;
    private readonly Dictionary<CellKey, CellContent> _previousContents = new();
    private bool _hasCapturedPreviousContents;

    public SetCellContentsSpreadsheetCommand(
        SpreadsheetEngine spreadsheetEngine,
        Dictionary<CellKey, CellContent> contents)
    {
        _spreadsheetEngine = spreadsheetEngine;
        _currentContents = contents;
    }

    protected override SpreadsheetEvent ExecuteInner()
    {
        if (!_hasCapturedPreviousContents)
        {
            foreach (var content in _currentContents)
            {
                _previousContents.Add(
                    content.Key,
                    new CellContent
                    {
                        RawInput = _spreadsheetEngine.GetRawCellText(content.Key),
                        Style = _spreadsheetEngine.GetCellStyle(content.Key)
                    });
            }

            _hasCapturedPreviousContents = true;
        }

        return SetContents(_currentContents);
    }

    protected override SpreadsheetEvent UnexecuteInner()
        => SetContents(_previousContents);

    private SpreadsheetEvent SetContents(
        Dictionary<CellKey, CellContent> contents)
    {
        var changedCells = new HashSet<CellKey>();
        foreach (var content in contents)
        {
            if (_spreadsheetEngine.SetCellText(content.Key, content.Value.RawInput)
                is SpreadsheetEvent.CellsChanged textChanged)
            {
                changedCells.UnionWith(textChanged.Cells);
            }

            if (_spreadsheetEngine.SetCellStyle(content.Key, content.Value.Style)
                is SpreadsheetEvent.CellsChanged styleChanged)
            {
                changedCells.UnionWith(styleChanged.Cells);
            }

            changedCells.Add(content.Key);
        }

        return new SpreadsheetEvent.CellsChanged(changedCells.ToList());
    }
}
