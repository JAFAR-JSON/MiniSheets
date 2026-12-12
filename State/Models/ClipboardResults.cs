using MiniSheets.Core.Model;

namespace MiniSheets.State;

public class ClipboardResults
{
    public string RawInput { get; set; } = string.Empty;
    public CellStyle? Style { get; set; }
    public bool IsInternal { get; init; }
    public CellKey? SourceCell { get; set; }
    public ClipboardOperation Operation { get; init; }
}
