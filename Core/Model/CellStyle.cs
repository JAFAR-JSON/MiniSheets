namespace MiniSheets.Core.Model;

public sealed record CellStyle
{
    public static readonly string[] PaletteColours =
    {
        "#000000", "#7F7F7F", "#D9D9D9", "#FFFFFF", "#C00000", "#FF0000", "#FFC000", "#FFFF00",
        "#92D050", "#00B050", "#00B0F0", "#0070C0", "#002060", "#7030A0", "#F4B183", "#BDD7EE"
    };

    public CellFormat Format { get; set; } = CellFormat.General;
    public int Decimals { get; set; } = 2;
    public CurrencyType? Currency { get; set; } = CurrencyType.EUR;
    public string? Fill { get; set; } = "#FFFFFF";
    public string? TextColor { get; set; } = "#000000";
    public bool HasBorders { get; set; } = false;
}
