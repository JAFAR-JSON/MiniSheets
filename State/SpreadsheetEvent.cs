using MiniSheets.Core.Model;

namespace MiniSheets.State;

/// <summary>
/// Represents the events that happen in a spreadsheet.
/// Currently (and probably for the duration of this project), this class will have one or two
/// possible constructors, so I'm not really sure if this is necessary,
/// but this kind of design seems less fragile in the long-run imo.
/// </summary>
public abstract record SpreadsheetEvent
{
    public sealed record CellsChanged(IEnumerable<CellKey> Cells) : SpreadsheetEvent;
    public sealed record Sequence    (IEnumerable<SpreadsheetEvent> Events) : SpreadsheetEvent;
}
