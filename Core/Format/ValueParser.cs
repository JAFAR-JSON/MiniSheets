using MiniSheets.Core.Formula;
using MiniSheets.Core.Model;
using MiniSheets.Shared;
using System.Collections.Immutable;
using System.Globalization;
using System.Diagnostics;

namespace MiniSheets.Core.Format;

/// <summary>
/// Takes a Cell and produces either an AstNode.Literal, or an AstNode tree. <br/>
///
/// This class deviated from the specification,
/// as instead of having TypeHandler classes, we instead have the ValueParser alone.
/// This is because the there's just not enough logic inside any of the Handlers individually to
/// warrant having them as seperate classes.
/// </summary>
public class ValueParser
{
    private readonly LocaleSettings _localeSettings;
    private readonly StyleManager   _styleManager  ;

    /// <summary>
    /// Basically an immutable array of "USD", "$", "EUR", and so on.
    /// Generated automatically from the CurrencyType enum.
    /// </summary>
    private static ImmutableArray<string> _currencyStrings { get; } =
        ImmutableArray.CreateRange<string>(
            new string[] { }
                .Concat(Enum.GetValues<CurrencyType>().Select(currencyType => currencyType.ToCurrencyCode()))
                .Concat(Enum.GetValues<CurrencyType>().Select(currencyType => currencyType.ToCurrencySign()))
        );

    public ValueParser
        (LocaleSettings localeSettings, StyleManager styleManager)
    {
        _localeSettings = localeSettings;
        _styleManager = styleManager;
    }

    public CellValue? AttemptParseBoolean(string raw)
        => raw.ToUpper() switch
        {
            "TRUE"  => new CellValue.Bool(true ),
            "FALSE" => new CellValue.Bool(false),
            _ => null
        };

    public CellValue? AttemptParseNumber(string raw)
        => AttemptParseDecimal(raw) switch
        {
            decimal d => new CellValue.Number((double) d),
            _ => null
        };

    /// <summary>
    /// Attempts to parse currency.
    /// <param name="styleId">
    /// The reference to a cell's style id.
    /// </param>
    /// NOTE: Makes changes to cell's style in some cases.
    /// If finds currency text inside
    /// and the cell's format is general, will convert it to a currency cell.
    /// If it finds no currency text and the cell has no currency, it will set the
    /// cell's currency to the locale's default currency.
    /// To see more, go to section 3.4.1 and check the "Handler's tried" column.
    /// </summary>
    public CellValue? AttemptParseCurrency(string raw, ref int styleId)
    {
        if (_styleManager.GetStyle(styleId) is not CellStyle style)
            throw new UnreachableException();

        if (AttemptParseCurrencyInner(raw) is (string withoutCurrency , CurrencyType currencyType))
        {
            if (style.Format is CellFormat.General)
                style = style with
                {
                    Format = CellFormat.Currency,
                    Decimals = 2,
                    Currency = currencyType,
                };
            else if (style.Format is CellFormat.Currency)
                style = style with
                {
                    Currency = currencyType,
                };

            raw = withoutCurrency;
        }
        else if (style.Format == CellFormat.Currency && style.Currency is null)
        {
            style = style with { Currency = _localeSettings.DefaultCurrency };
        }

        // SetStyle has to happen inside of this 'if', since AttemptParseDecimal can fail.
        if (AttemptParseDecimal(raw) is decimal d)
        {
            styleId = _styleManager.SetStyle(style);
            return new CellValue.Decimal(d);
        }

        return null;
    }

    private (string, CurrencyType)? AttemptParseCurrencyInner(string initText)
    {
        string text = initText.Trim();
        CurrencyType? currencyTypeOrNull = null;

        string? startCurrencyString = _currencyStrings.FirstOrDefault(c =>
            text.StartsWith(c, StringComparison.OrdinalIgnoreCase) &&
            text.Length > c.Length);

        if (startCurrencyString is not null)
        {
            text = text.Substring(startCurrencyString.Length).Trim();
            currencyTypeOrNull = startCurrencyString.ToCurrency();
        }

        string? endCurrencyString = _currencyStrings.FirstOrDefault(c =>
            text.EndsWith(c, StringComparison.OrdinalIgnoreCase) &&
            text.Length > c.Length);

        if (endCurrencyString is not null)
        {
            if (currencyTypeOrNull is not null)
                return null;
            text = text.Substring(0, text.Length - endCurrencyString.Length).Trim();
            currencyTypeOrNull = endCurrencyString.ToCurrency();
        }

        return currencyTypeOrNull is CurrencyType currencyType
            ? (text, currencyType)
            : null;
    }

    private decimal? AttemptParseDecimal(string text)
    {
        string? canonizedText = NumberCanonizer.Canonize(text);

        if (canonizedText is null)
        {
            return null;
        }

        var styles = NumberStyles.AllowThousands
            | NumberStyles.AllowDecimalPoint
            | NumberStyles.AllowExponent
            | NumberStyles.AllowLeadingSign;

        var nfi = new NumberFormatInfo();
        nfi.NumberDecimalSeparator  = _localeSettings.DecimalSeperator  ;
        nfi.NumberGroupSeparator    = _localeSettings.ThousandsSeperator;

        if (decimal.TryParse(canonizedText, styles, nfi, out decimal convertedDecimal))
        {
            return convertedDecimal;
        }
        else
        {
            return null;
        }
    }

    public CellValue? AttemptParseDate(string raw)
    {
        string text = raw.Trim();

        return AttemptParseDateWithFormat(text, _localeSettings.ShortDate)
            ?? AttemptParseDateWithFormat(text, "yyyy-MM-dd")
            ?? null;
    }

    private CellValue? AttemptParseDateWithFormat(string text, string format)
    {
        try
        {
            DateOnly date = DateOnly.ParseExact(text, format);
            return new CellValue.Date(date);
        }
        catch (FormatException) {}

        return null;
    }
}
