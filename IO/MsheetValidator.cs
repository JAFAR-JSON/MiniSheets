using MiniSheets.Core.Model;

namespace MiniSheets.IO;

// NOT_SPECIFICATION: In the specification the validation is a part of `WorkbookSerializer`,
// it is a separate class here so that the serializer doesn't get too long.
// Checks an opened .msheet file before it is turned into a Workbook (8.3).
// Any failure rejects the whole file, so the first problem that is found gets thrown.
// The messages never contain cell contents, since they end up in the log file (3.11.3).
// Unknown fields don't need to be checked, the JSON parsing already ignores them.
public class MsheetValidator
{
    private const int maxNameLength  = 31;
    private const int maxRawLength   = 32767;
    private const int maxColumn      = 701; // "ZZ", the columns start from 0.
    private const int maxRow         = 10000;
    private const int minColumnWidth = 20;
    private const int maxColumnWidth = 1000;
    private const int minRowHeight   = 16;
    private const int maxRowHeight   = 400;

    // The 16 colours of the palette (3.4.5), a style can't use any other colour.
    private static readonly HashSet<string> paletteColours = new(CellStyle.PaletteColours, StringComparer.OrdinalIgnoreCase);

    private static readonly char[] forbiddenNameChars = { '!', ':', '/', '\\', '?', '*', '[', ']' };

    public void Validate(MsheetFile file)
    {
        if (file.Format != WorkbookSerializer.Format || file.Version < 1)
            throw new WorkbookFileException(WorkbookSerializer.InvalidFormatCheck);
        // A newer version gets its own message (M-06), so it is checked before everything else.
        if (file.Version > WorkbookSerializer.Version)
            throw new WorkbookFileException(WorkbookSerializer.VersionAbove1Check, isNewerVersion: true);

        if (!IsGuid(file.Id))
            throw new WorkbookFileException(WorkbookSerializer.InvalidIdCheck);
        if (!WorkbookSerializer.IsDateText(file.CreatedAt) || !WorkbookSerializer.IsDateText(file.ModifiedAt))
            throw new WorkbookFileException(WorkbookSerializer.InvalidDateTimeCheck);

        if (file.Styles == null || file.Styles.Count == 0 || file.Styles[0] != new MsheetStyle())
            throw new WorkbookFileException(WorkbookSerializer.Style0Check);
        for (int styleId = 1; styleId < file.Styles.Count; styleId++)
        {
            if (file.Styles[styleId] == null)
                throw new WorkbookFileException(WorkbookSerializer.StyleCheck(styleId));
            ValidateStyle(file.Styles[styleId], styleId);
        }

        if (file.Sheets == null || file.Sheets.Count < 1 || file.Sheets.Count > 32)
            throw new WorkbookFileException(WorkbookSerializer.SheetCountCheck);

        var seenIds = new HashSet<Guid>();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < file.Sheets.Count; i++)
        {
            int sheetNumber = i + 1;
            MsheetSheet? sheet = file.Sheets[i];
            if (sheet == null)
                throw new WorkbookFileException(WorkbookSerializer.InvalidFormatCheck);
            if (!IsGuid(sheet.Id))
                throw new WorkbookFileException(WorkbookSerializer.SheetCheck(sheetNumber, WorkbookSerializer.InvalidIdCheck));
            if (!seenIds.Add(Guid.Parse(sheet.Id!)))
                throw new WorkbookFileException(WorkbookSerializer.SheetCheck(sheetNumber, WorkbookSerializer.DuplicateIdCheck));
            if (!IsValidSheetName(sheet.Name))
                throw new WorkbookFileException(WorkbookSerializer.SheetCheck(sheetNumber, WorkbookSerializer.NameRulesCheck));
            if (!seenNames.Add(sheet.Name!.Trim()))
                throw new WorkbookFileException(WorkbookSerializer.SheetCheck(sheetNumber, WorkbookSerializer.DuplicateNameCheck));

            ValidateSheet(sheet, sheetNumber, file.Styles.Count);
        }

        if (!IsGuid(file.ActiveSheetId) || !seenIds.Contains(Guid.Parse(file.ActiveSheetId!)))
            throw new WorkbookFileException(WorkbookSerializer.UnknownActiveSheetCheck);

        // The workbook model still keeps one sheet. A file that passed 8.3 with 2 to 32 sheets
        // cannot be stored, so it is rejected after the specification's own checks.
        if (file.Sheets.Count != 1)
            throw new WorkbookFileException("not exactly 1 sheet");
    }

    private static void ValidateSheet(MsheetSheet sheet, int sheetNumber, int styleCount)
    {
        foreach (KeyValuePair<int, int> pair in sheet.ColWidths ?? new())
        {
            if (pair.Key < 0 || pair.Key > maxColumn || pair.Value < minColumnWidth || pair.Value > maxColumnWidth)
                throw new WorkbookFileException(WorkbookSerializer.SheetCheck(sheetNumber, WorkbookSerializer.SizeCheck));
        }

        // Row-height keys in the file format start from 0 (8.2.2).
        foreach (KeyValuePair<int, int> pair in sheet.RowHeights ?? new())
        {
            if (pair.Key < 0 || pair.Key >= maxRow || pair.Value < minRowHeight || pair.Value > maxRowHeight)
                throw new WorkbookFileException(WorkbookSerializer.SheetCheck(sheetNumber, WorkbookSerializer.SizeCheck));
        }

        foreach (KeyValuePair<string, MsheetCell> pair in sheet.Cells ?? new())
        {
            CellKey? cellKey = WorkbookSerializer.ToCellKey(pair.Key);
            if (cellKey == null || cellKey.Value.Column > maxColumn || cellKey.Value.Row < 1 || cellKey.Value.Row > maxRow)
                throw new WorkbookFileException(WorkbookSerializer.SheetCheck(sheetNumber, WorkbookSerializer.CellKeyCheck));

            // The cell itself can be null too, e.g. "A1": null.
            string? raw = pair.Value?.Raw;
            if (raw == null || raw.Length > maxRawLength || raw.Contains('\n') || raw.Contains('\r'))
                throw new WorkbookFileException(WorkbookSerializer.CellCheck(sheetNumber, pair.Key, WorkbookSerializer.RawCheck));

            int styleId = pair.Value!.Style ?? 0;
            if (styleId < 0 || styleId >= styleCount)
                throw new WorkbookFileException(WorkbookSerializer.CellCheck(sheetNumber, pair.Key, WorkbookSerializer.UnknownStyleIndexCheck));
        }
    }

    private static void ValidateStyle(MsheetStyle style, int styleId)
    {
        if (style.Format != null && !Enum.GetNames<CellFormat>().Contains(style.Format))
            throw new WorkbookFileException(WorkbookSerializer.StyleCheck(styleId));
        if (style.Currency != null && !Enum.GetNames<CurrencyType>().Contains(style.Currency))
            throw new WorkbookFileException(WorkbookSerializer.StyleCheck(styleId));

        // Currency allows up to 4 decimals, Number (and the rest) up to 10 (5.1).
        int maxDecimals = style.Format == nameof(CellFormat.Currency) ? 4 : 10;
        if (style.Decimals != null && (style.Decimals < 0 || style.Decimals > maxDecimals))
            throw new WorkbookFileException(WorkbookSerializer.StyleCheck(styleId));

        if (style.Fill != null && !paletteColours.Contains(style.Fill))
            throw new WorkbookFileException(WorkbookSerializer.StyleCheck(styleId));
        if (style.TextColor != null && !paletteColours.Contains(style.TextColor))
            throw new WorkbookFileException(WorkbookSerializer.StyleCheck(styleId));
    }

    // 1 to 31 characters after trimming, none of ! : / \ ? * [ ] (3.1).
    private static bool IsValidSheetName(string? name)
    {
        if (name == null)
            return false;

        string trimmed = name.Trim();
        return trimmed.Length >= 1
            && trimmed.Length <= maxNameLength
            && trimmed.IndexOfAny(forbiddenNameChars) == -1;
    }

    private static bool IsGuid(string? text)
        => Guid.TryParse(text, out _);
}
