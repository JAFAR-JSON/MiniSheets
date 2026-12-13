using MiniSheets.Core.Model;

namespace MiniSheets.State;

public class CellContent
{
    public CellKey TargetCell { get; set; }
    public string RawInput { get; set; } = string.Empty;
    public CellStyle? Style { get; set; }
    public CellKey? SourceCell { get; set; }
}