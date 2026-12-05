using MiniSheets.Core.Model;

namespace MiniSheets.Core.Formula;

public abstract record SpreadsheetEvent
{
    public sealed record CellChanged(CellKey CellKey) : SpreadsheetEvent;
}
