using System.Diagnostics;
using MiniSheets.Core.Model;
using MiniSheets.Core.Formula;
using System.Globalization;

namespace MiniSheets.Core.Format;

/// <summary>
/// Takes a Cell, and produces a string that is then to be displayed.<br/>
///
/// Relevant section: 3.4.3;
/// Section 3.4.3 is not very clear, since, as far as I understand,
/// currency format cells are ONLY supposed to use decimals (NFR-08).
/// </summary>
public class ValueFormatter
{
    private readonly StyleManager _styleManager;
    private readonly LocaleSettings _localeSettings;

    public ValueFormatter(StyleManager styleManager, LocaleSettings localeSettings)
    {
        _styleManager = styleManager;
        _localeSettings = localeSettings;
    }

    // TODO: In DisplayCurrencyRule (and maybe DisplayNumberRule),
    // trailing zeroes are not trimmed.
    public string Format(Cell cell)
        => cell.Value switch
        {
            CellValue.Empty   v => "",
            CellValue.Number  v => FormatDouble(cell, v.Value),
            CellValue.Decimal v => FormatDecimal(cell, v.Value),
            CellValue.Text    v => v.Value.ToString(),
            CellValue.Bool    v => v.Value.ToString().ToUpper(),
            CellValue.Date    v => v.Value.ToString(_localeSettings.ShortDate),
            CellValue.Error   v => v.ToText(),
            _ => throw new UnreachableException()
        };

    /// <summary>
    /// Produces string based on the rules as defined in section 3.4.3;
    /// </summary>
    private string FormatDouble(Cell cell, double d)
    {
        if (_styleManager.GetStyle(cell.StyleId) is not CellStyle style)
            throw new UnreachableException(cell.StyleId.ToString());

        return style.Format switch
        {
            CellFormat.General => DisplayGeneralNumberRule(style, d),
            CellFormat.Number  => DisplayNumberRule(style, d),
            CellFormat.Currency => DisplayCurrencyRule(style, (decimal) d),
            CellFormat.Date    => DisplayGeneralNumberRule(style, d),
            _ => throw new UnreachableException($"Cell that stores doubles cannot be of format '{style.Format}'.")
        };
    }

    /// <summary>
    /// Produces string based on the rules as defined in section 3.4.3;
    /// Does not display numbers, since currencies can only be represented by decimals.
    /// (Also, numbers should not be able to reach currency cells, if other parts of the code work correctly).
    /// </summary>
    public string FormatDecimal(Cell cell, decimal d)
    {
        if (_styleManager.GetStyle(cell.StyleId) is not CellStyle style)
            throw new UnreachableException(cell.StyleId.ToString());

        return style.Format switch
        {
            CellFormat.General  => DisplayGeneralNumberRule(style, d),
            CellFormat.Number   => DisplayNumberRule(style, (double) d),
            CellFormat.Currency => DisplayCurrencyRule(style, d),
            CellFormat.Date     => DisplayGeneralNumberRule(style, d),
            _ => throw new UnreachableException($"Cell that stores decimals cannot be of format '{style.Format}'.")
        };
    }

    private string DisplayGeneralNumberRule(CellStyle style, double d)
        => DisplayGeneralNumberRule(style, (decimal) d);

    private string DisplayGeneralNumberRule(CellStyle style, decimal d)
    {
        int decimals = style.Decimals < 0
            ? 0
            : (style.Decimals > 10 ? 10 : style.Decimals);
        int degree = GetOrderOfMagnitude(d);

        const int lowerLimit =  15;
        const int upperLimit = -10;
        bool scientific = d != 0 && (degree >= lowerLimit || degree < upperLimit);

        string format = "0";
        if (decimals > 0)
            format += "." + new string('#', decimals);

        if (scientific)
            format += "E+0";

        var numberFormat = new NumberFormatInfo
        {
            NumberDecimalSeparator = _localeSettings.DecimalSeperator,
            NumberGroupSeparator   = _localeSettings.ThousandsSeperator
        };

        return d.ToString(format, numberFormat);
    }


    private string DisplayNumberRule(CellStyle style, double d)
    {
        int decimals = style.Decimals < 0
            ? 0
            : (style.Decimals > 10 ? 10 : style.Decimals);

        double rounded = Math.Round(d, decimals, MidpointRounding.AwayFromZero);

        var numberFormat = new NumberFormatInfo
        {
            NumberDecimalSeparator = _localeSettings.DecimalSeperator,
            NumberGroupSeparator   = _localeSettings.ThousandsSeperator
        };

        return rounded.ToString($"N{decimals}", numberFormat);
    }

    private string DisplayCurrencyRule(CellStyle style, decimal d)
    {
        int decimals = style.Decimals < 0
            ? 0
            : (style.Decimals > 10 ? 10 : style.Decimals);

        decimal rounded = Math.Round(d, decimals, MidpointRounding.AwayFromZero);

        var numberFormat = new NumberFormatInfo
        {
            NumberDecimalSeparator = _localeSettings.DecimalSeperator,
            NumberGroupSeparator   = _localeSettings.ThousandsSeperator
        };

        if (style.Currency is not CurrencyType currencyType)
            currencyType = _localeSettings.DefaultCurrency;

        string formattedNumber = rounded.ToString($"N{decimals}", numberFormat);

        return _localeSettings.CurrentLocale switch
        {
            LocaleType.EN_US => currencyType.ToCurrencySign() + formattedNumber,
            LocaleType.LT_LT => formattedNumber + " " + currencyType.ToCurrencySign(),
            _ => throw new UnreachableException("Unknown locale type found.")
        };
    }

    private int GetOrderOfMagnitude(double d)
        => GetOrderOfMagnitude((decimal) d);

    private int GetOrderOfMagnitude(decimal d)
    {
        if (d == 0)
            return 0; // We assume 0 is 0 for our purposes.

        decimal newD = Math.Abs(d);
        int degree = 0;

        while (newD >= 10)
        {
            newD /= 10;
            degree++;
        }

        while (newD < 1)
        {
            newD *= 10;
            degree--;
        }

        return degree;
    }
}
