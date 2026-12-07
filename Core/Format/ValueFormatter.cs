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
            // CellValue.Number  v => v.Value.ToString(),
            // CellValue.Decimal v => v.Value.ToString(),
            CellValue.Number  v => FormatCurrency(cell, v.Value),
            CellValue.Decimal v => FormatCurrency(cell, v.Value),
            CellValue.Text    v => v.Value.ToString(),
            CellValue.Bool    v => v.Value.ToString(),
            CellValue.Date    v => v.Value.ToString(),
            CellValue.Error   v => v.Value.ToString(),
            _ => throw new UnreachableException()
        };

    public string FormatCurrency(Cell cell, double d)
        => FormatCurrency(cell, (decimal) d);

    public string FormatCurrency(Cell cell, decimal d)
    {
        if (_styleManager.GetStyle(cell.StyleId) is not CellStyle style)
            throw new UnreachableException(cell.StyleId.ToString());

        if (style.Format is not CellFormat.Currency)
            return d.ToString();

        CurrencyType currencyType = style.Currency;
        Console.WriteLine($"DEGUG: FormatCurrency({currencyType})");

        if (currencyType is CurrencyType.DEFAULT)
            currencyType = _localeSettings.DefaultCurrency;

        string currencyString = currencyType switch
        {
            CurrencyType.EUR => "EUR",
            CurrencyType.USD => "USD",
            CurrencyType.GBP => "GBP",
            _ => ""
        };

        return d.ToString() + " " + currencyString;
    }

    // public string Format(Cell cell)
    //     => cell.Value switch
    //     {
    //         CellValue.Empty   v => "",
    //         CellValue.Number  v => FormatNumber (v, cell.StyleId),
    //         // CellValue.Decimal v => FormatDecimal(v, cell.StyleId),
    //         CellValue.Text    v => v.Value.ToString(),
    //         CellValue.Bool    v => v.Value.ToString(),
    //         CellValue.Date    v => FormatDate(v, cell.StyleId),
    //         CellValue.Error   v => v.Value.ToString(),
    //         _ => throw new UnreachableException()
    //     };

    // private string FormatNumber(CellValue.Number numberValue, int styleId)
    // {
    //     if (_styleManager.GetStyle(styleId) is not { } style)
    //     {
    //         throw new UnreachableException();
    //     }
    //
    //     switch (style)
    //     {
    //     }
    //
    //     return "";
    // }

    // private string FormatNumber(CellValue.Number numberValue, int styleId)
    // {
    // }
    
    // private string FormatDate(CellValue.Date dateValue, int styleId)
    // {
    // }
}
