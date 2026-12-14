namespace MiniSheets.Core.Model;

/// <summary>
/// Represents the CellValue, as defined in section 8.2.5;<br/>
/// </summary>
public abstract record CellValue
{
    public sealed   record Empty   () : CellValue;
    public sealed   record Number  (double Value) : CellValue;
    public sealed   record Decimal (decimal Value) : CellValue;
    public sealed   record Text    (string Value) : CellValue;
    public sealed   record Bool    (bool Value) : CellValue;
    public sealed   record Date    (DateOnly Value) : CellValue;
    public abstract record Error   () : CellValue
    {
        public sealed record Generic() : Error;
        public sealed record Name   () : Error;
        public sealed record Ref    () : Error;
        public sealed record Value  () : Error;
        public sealed record DivBy0 () : Error;
        public sealed record Num    () : Error;
        public sealed record Circ   () : Error;
    }
}
