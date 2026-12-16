using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using MiniSheets.Core.Model;
using MiniSheets.Shared;

namespace MiniSheets.IO;

// Converts the Workbook to and from the .msheet JSON text (8.3).
// Following the specification's package diagram, this never touches the disk,
// the reading and writing of the file itself is done somewhere else.
public class WorkbookSerializer
{
    public const string Format  = "minisheets";
    public const int    Version = 1;

    public static string InvalidWorkbookText(string fileName)
        => $"“{fileName}” is not a valid MiniSheets workbook.";

    public static string NewerVersionText(string fileName)
        => $"“{fileName}” was saved by a newer version of MiniSheets.";

    public const string InvalidJsonCheck = "invalid JSON";
    public const string InvalidFormatCheck = "invalid format";
    public const string VersionAbove1Check = "version above 1";
    public const string InvalidIdCheck = "invalid id";
    public const string InvalidDateTimeCheck = "invalid date-time";
    public const string SheetCountCheck = "not 1 to 32 sheets";
    public const string DuplicateIdCheck = "duplicate id";
    public const string DuplicateNameCheck = "duplicate name";
    public const string NameRulesCheck = "name breaks the rules of 3.1";
    public const string UnknownActiveSheetCheck = "unknown activeSheetId";
    public const string CellKeyCheck = "cell key outside A1:ZZ10000";
    public const string RawCheck = "raw longer than 32 767 characters or containing a line break";
    public const string UnknownStyleIndexCheck = "unknown style index";
    public const string InvalidStyleValueCheck = "invalid style value";
    public const string SizeCheck = "size outside the limits of 5.1";
    public const string Style0Check = "style 0: not {}";

    public static string SheetCheck(int sheetNumber, string check)
        => $"sheet {sheetNumber}: {check}";

    public static string CellCheck(int sheetNumber, string cell, string check)
        => $"sheet {sheetNumber}, cell {cell}: {check}";

    public static string StyleCheck(int styleId)
        => $"style {styleId}: {InvalidStyleValueCheck}";

    private const string dateFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";
    private const DateTimeStyles dateStyles = DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal;
    private static readonly string[] dateFormats = { dateFormat, "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'" };

    private static readonly MsheetJsonContext _jsonContext = new
    (
        new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = true,
            // The specification wants LF line endings, on Windows the default would be CRLF.
            NewLine = "\n",
            // Otherwise letters like 'ą' or 'š' in sheet names and cells would be written as ą.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }
    );

    private readonly MsheetValidator _validator = new();

    public string Serialize(Workbook workbook)
    {
        // Index 0 is always the default style. The rest are added in the order the cells use them,
        // this way the styles that are not used by any cell are dropped, like the specification wants.
        // MsheetStyle is a record, so two styles with the same fields are the same key,
        // and identical styles are saved only once (8).
        List<MsheetStyle> styles = new() { new MsheetStyle() };
        Dictionary<MsheetStyle, int> newStyleIds = new() { [new MsheetStyle()] = 0 };
        Sheet sheet = workbook.Sheet;
        Dictionary<string, MsheetCell> cells = new();

        IEnumerable<KeyValuePair<CellKey, Cell>> orderedCells = sheet.Cells
            .OrderBy(pair => pair.Key.Row)
            .ThenBy(pair => pair.Key.Column);

        foreach (KeyValuePair<CellKey, Cell> pair in orderedCells)
        {
            MsheetStyle style = ToMsheetStyle(workbook.Styles.GetValueOrDefault(pair.Value.StyleId) ?? new CellStyle());
            if (!newStyleIds.TryGetValue(style, out int newStyleId))
            {
                newStyleId = styles.Count;
                newStyleIds[style] = newStyleId;
                styles.Add(style);
            }

            // A cell with an empty raw and the default style counts as removed, so it isn't saved.
            if (pair.Value.Raw == "" && newStyleId == 0)
            {
                continue;
            }

            cells[ToAddress(pair.Key)] = new MsheetCell
            (
                Raw: pair.Value.Raw,
                Style: newStyleId != 0 ? newStyleId : null
            );
        }

        // File still needs a sheet id
        Guid sheetId = Guid.NewGuid();

        List<MsheetSheet> sheets = new()
        {
            new MsheetSheet
            (
                Id: sheetId.ToString(),
                Name: sheet.Name,
                ColWidths: new Dictionary<int, int>(sheet.ColumnWidths),
                RowHeights: sheet.RowHeights.ToDictionary(pair => pair.Key - 1, pair => pair.Value),
                Cells: cells
            )
        };

        MsheetFile file = new MsheetFile
        (
            Format: Format,
            Version: Version,
            Id: workbook.Id.ToString(),
            CreatedAt: ToDateText(workbook.CreatedAt),
            ModifiedAt: ToDateText(workbook.ModifiedAt),
            ActiveSheetId: sheetId.ToString(),
            Styles: styles,
            Sheets: sheets
        );

        return JsonSerializer.Serialize(file, _jsonContext.MsheetFile);
    }

    // Throws a WorkbookFileException if the file is not valid, otherwise all the parsing below can't fail.
    public Workbook Deserialize(string json)
    {
        MsheetFile? file;
        try
        {
            file = JsonSerializer.Deserialize(json, _jsonContext.MsheetFile);
        }
        catch (JsonException exception)
        {
            throw new WorkbookFileException(InvalidJsonCheck, exception);
        }

        if (file == null)
        {
            throw new WorkbookFileException(InvalidJsonCheck);
        }
        _validator.Validate(file);

        Workbook workbook = new Workbook(Guid.Parse(file.Id!));
        workbook.CreatedAt  = ParseDateText(file.CreatedAt!);
        workbook.ModifiedAt = ParseDateText(file.ModifiedAt!);

        List<MsheetStyle> styles = file.Styles ?? new();
        for (int styleId = 0; styleId < styles.Count; styleId++)
        {
            workbook.Styles[styleId] = ToCellStyle(styles[styleId]);
        }

        MsheetSheet msheetSheet = file.Sheets![0];
        Sheet sheet = new Sheet(msheetSheet.Name ?? "");

        foreach (KeyValuePair<int, int> pair in msheetSheet.ColWidths ?? new())
        {
            sheet.ColumnWidths[pair.Key] = pair.Value;
        }

        foreach (KeyValuePair<int, int> pair in msheetSheet.RowHeights ?? new())
        {
            sheet.RowHeights[pair.Key + 1] = pair.Value;
        }

        foreach (KeyValuePair<string, MsheetCell> pair in msheetSheet.Cells ?? new())
        {
            Cell cell = new Cell();
            cell.Raw = pair.Value.Raw!;
            cell.StyleId = pair.Value.Style ?? 0;
            sheet.Cells[ToCellKey(pair.Key)!.Value] = cell;
        }

        workbook.Sheet = sheet;

        return workbook;
    }

    // The fields that are the same as in a new CellStyle are left out of the file.
    private static MsheetStyle ToMsheetStyle(CellStyle style)
    {
        CellStyle defaultStyle = new CellStyle();

        return new MsheetStyle
        (
            Format:    style.Format     != defaultStyle.Format     ? style.Format.ToString()   : null,
            Decimals:  style.Decimals   != defaultStyle.Decimals   ? style.Decimals            : null,
            Currency:  style.Currency   != defaultStyle.Currency   ? (style.Currency ?? defaultStyle.Currency).ToString() : null,
            Fill:      style.Fill       != defaultStyle.Fill       ? style.Fill                : null,
            TextColor: style.TextColor  != defaultStyle.TextColor  ? style.TextColor           : null,
            Borders:   style.HasBorders != defaultStyle.HasBorders ? style.HasBorders          : null
        );
    }

    private static CellStyle ToCellStyle(MsheetStyle msheetStyle)
    {
        CellStyle style = new CellStyle();

        if (msheetStyle.Format != null)
        {
            style.Format = Enum.Parse<CellFormat>(msheetStyle.Format);
        }
        if (msheetStyle.Decimals != null)
        {
            style.Decimals = msheetStyle.Decimals.Value;
        }
        if (msheetStyle.Currency != null)
        {
            style.Currency = Enum.Parse<CurrencyType>(msheetStyle.Currency);
        }
        if (msheetStyle.Fill != null)
        {
            style.Fill = msheetStyle.Fill;
        }
        if (msheetStyle.TextColor != null)
        {
            style.TextColor = msheetStyle.TextColor;
        }
        if (msheetStyle.Borders != null)
        {
            style.HasBorders = msheetStyle.Borders.Value;
        }

        return style;
    }

    // CellKey(0, 1) -> "A1", columns start from 0 and rows start from 1.
    private static string ToAddress(CellKey cellKey)
        => ColumnEncodingConverter.Encode(cellKey.Column) + cellKey.Row.ToString(CultureInfo.InvariantCulture);

    // "A1" -> CellKey(0, 1), null if the address is not valid.
    // Internal, since MsheetValidator uses it to check the cell keys.
    internal static CellKey? ToCellKey(string address)
    {
        string letters = new string(address.TakeWhile(char.IsAsciiLetterUpper).ToArray());
        string digits  = address.Substring(letters.Length);

        // "A01" is not allowed, otherwise "A1" and "A01" would be two keys for the same cell.
        int? column = ColumnEncodingConverter.Decode(letters);
        if (column == null || digits.StartsWith('0') || !int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int row))
        {
            return null;
        }

        return new CellKey(column.Value, row);
    }

    private static string ToDateText(DateTime date)
        => date.ToUniversalTime().ToString(dateFormat, CultureInfo.InvariantCulture);

    // Only ISO 8601 in UTC is accepted (8.2.1), with or without the milliseconds.
    // Internal, since MsheetValidator uses it to check the dates.
    internal static bool IsDateText(string? text)
        => DateTime.TryParseExact(text, dateFormats, CultureInfo.InvariantCulture, dateStyles, out _);

    private static DateTime ParseDateText(string text)
        => DateTime.ParseExact(text, dateFormats, CultureInfo.InvariantCulture, dateStyles);
}
