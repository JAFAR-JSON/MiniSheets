using System.Diagnostics;
using MiniSheets.Core.Model;
using MiniSheets.Core.Formula;

namespace MiniSheets.Core.Format;

public class ValueFormatter
{
    private readonly StyleManager _styleManager;
    private readonly LocaleSettings _localeSettings;

    public ValueFormatter(StyleManager styleManager, LocaleSettings localeSettings)
    {
        _styleManager = styleManager;
        _localeSettings = localeSettings;
    }

    public string Format(Cell cell)
        => cell.Value switch
        {
            CellValue.Empty   v => "",
            CellValue.Number  v => FormatDouble(cell, v.Value),
            CellValue.Decimal v => FormatDecimal(cell, v.Value),
            CellValue.Text    v => v.Value.ToString(),
            CellValue.Bool    v => v.Value.ToString(),
            CellValue.Date    v => v.Value.ToString(_localeSettings.ShortDate),
            CellValue.Error   v => v.Value.ToString(),
            _ => throw new UnreachableException()
        };

    // public string FormatCurrency(Cell cell, double d)
    //     => FormatCurrency(cell, (decimal) d);
    public string FormatDouble(Cell cell, double d)
    {
        if (_styleManager.GetStyle(cell.StyleId) is not CellStyle style)
            throw new UnreachableException(cell.StyleId.ToString());

        if (style.Format is CellFormat.Currency)
            throw new UnreachableException("Cell that stores doubles cannot be of format 'Currency'.");

        // Console.WriteLine($"DEGUG: FormatDouble(style: {style})");

        return StringifyNumber(style, d);
    }

    public string FormatDecimal(Cell cell, decimal d)
    {
        if (_styleManager.GetStyle(cell.StyleId) is not CellStyle style)
            throw new UnreachableException(cell.StyleId.ToString());

        string stringified = StringifyNumber(style, d);
        if (style.Format is not CellFormat.Currency)
            return stringified;

        if (style.Currency is not CurrencyType currencyType)
            currencyType = _localeSettings.DefaultCurrency;

        // Console.WriteLine($"DEGUG: FormatDecimal(style: {style})");

        string currencyString = currencyType.ToCurrencySign();

        return stringified + " " + currencyString;
    }

    private string StringifyNumber(CellStyle style, double d)
        => d.ToString($"n{style.Decimals}");

    private string StringifyNumber(CellStyle style, decimal d)
        => d.ToString($"n{style.Decimals}");

    // private string FormatDate(CellValue.Date dateValue, int styleId)
    // {
    // }
}
