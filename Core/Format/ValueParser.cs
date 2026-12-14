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
    private readonly Parser         _parser        ;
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
                .Concat(Enum.GetValues<CurrencyType>().Select(currencyType => currencyType.ToCurrencyCode()))
        );

    public ValueParser
        (Parser parser, LocaleSettings localeSettings, StyleManager styleManager)
    {
        _parser = parser;
        _localeSettings = localeSettings;
        _styleManager = styleManager;
    }

    public AstNode Parse(Cell cell)
    {
        string text = cell.Raw;
        CellFormat format = _styleManager.GetStyle(cell.StyleId).Format;

        if (string.IsNullOrEmpty(text))
        {
            return new AstNode.Literal(new CellValue.Empty());
        }

        if (text.Length >= 1 && text[0] == '\'')
        {
            return new AstNode.Literal(new CellValue.Text(text.Substring(1)));
        }
        else if (text.Length >= 1 && text[0] == '=')
        {
            return format is CellFormat.Text
                ? new AstNode.Literal(new CellValue.Text(text))
                : _parser.ParseText(text.Substring(1));
        }

        return format switch
        {
            CellFormat.General => HandleBoolean(cell)
                ?? HandleNumber(cell)
                ?? HandleCurrency(cell)
                ?? HandleDate(cell)
                ?? new AstNode.Literal(new CellValue.Text(text)),

            CellFormat.Text => new AstNode.Literal(new CellValue.Text(text)),

            CellFormat.Number   => HandleNumber  (cell) ?? ReturnError(),
            CellFormat.Currency => HandleCurrency(cell) ?? ReturnError(),
            CellFormat.Date     => HandleDate    (cell) ?? ReturnError(),
            _ => ReturnError()
        };
    }

    private AstNode ReturnError()
        => new AstNode.Literal(new CellValue.Error.Value());

    public AstNode? HandleBoolean(Cell cell)
        => cell.Raw.ToUpper() switch
        {
            "TRUE"  => new AstNode.Literal(new CellValue.Bool(true )),
            "FALSE" => new AstNode.Literal(new CellValue.Bool(false)),
            _ => null
        };

    private AstNode? HandleNumber(Cell cell)
    {
        return AttemptParseDecimal(cell.Raw) switch
        {
            decimal d => new AstNode.Literal(new CellValue.Number((double) d)),
            _ => null
        };
    }

    private AstNode? HandleCurrency(Cell cell)
    {
        if (_styleManager.GetStyle(cell.StyleId) is not CellStyle style)
            throw new UnreachableException();

        if (AttemptParseCurrency(cell.Raw) is (string withoutCurrency , CurrencyType currencyType))
        {
            if (style.Format is CellFormat.General)
                style = style with
                {
                    Format = CellFormat.Currency,
                    Decimals = 2,
                    Currency = currencyType,
                };
        }
        else
        {
            style = style with { Currency = _localeSettings.DefaultCurrency };
        }

        cell.StyleId = _styleManager.SetStyle(style);
        // Console.WriteLine($"DEBUG: HandleCurrencyStyleChanges(style: {style})");

        return AttemptParseDecimal(cell.Raw) is decimal d
            ? new AstNode.Literal(new CellValue.Decimal(d))
            : null;
    }

    private (string, CurrencyType)? AttemptParseCurrency(string initText)
    {
        string text = initText.Trim();
        CurrencyType? currencyTypeOrNull = null;

        if (_currencyStrings.FirstOrDefault(c => text.StartsWith(c)) is string startCurrencyString)
        {
            text = text.Substring(startCurrencyString.Length, text.Length - 1);
            currencyTypeOrNull = startCurrencyString.ToCurrency();
        }

        if (_currencyStrings.FirstOrDefault(c => text.EndsWith(c)) is string endCurrencyString)
        {
            if (currencyTypeOrNull is not null)
                return null;

            text = text.Substring(0, text.Length - endCurrencyString.Length - 1);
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

        // I don't like this thing :/
        var nfi = new NumberFormatInfo();
        nfi.NumberDecimalSeparator = _localeSettings.DecimalSeperator  ;
        nfi.NumberGroupSeparator   = _localeSettings.ThousandsSeperator;

        if (decimal.TryParse(canonizedText, nfi, out decimal convertedDecimal))
        {
            return convertedDecimal;
        }
        else
        {
            return null;
        }
    }

    public AstNode? HandleDate(Cell cell)
    {
        string text = cell.Raw.Trim();

        return HandleDateWithFormat(text, _localeSettings.ShortDate)
            ?? HandleDateWithFormat(text, "yyyy-MM-dd")
            ?? null;
    }

    private AstNode? HandleDateWithFormat(string text, string format)
    {
        try
        {
            DateOnly date = DateOnly.ParseExact(text, format);
            return new AstNode.Literal(new CellValue.Date(date));
        }
        catch (FormatException) {}

        return null;
    }

    private bool IsDigit(char character)
        => character switch
        {
            '0' => true,
            '1' => true,
            '2' => true,
            '3' => true,
            '4' => true,
            '5' => true,
            '6' => true,
            '7' => true,
            '8' => true,
            '9' => true,
            _ => false,
        };
}
