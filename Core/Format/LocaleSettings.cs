using System.Diagnostics;
using System.Globalization;
using MiniSheets.Core.Model;

namespace MiniSheets.Core.Format;

/// <summary>
/// Returns strings representing the various settings defined in section 3.12.
/// Returned strings depend on the current locale, set withing the class.
/// </summary>
public class LocaleSettings
{
    public LocaleType CurrentLocale { get; set; }
    public bool IsUsingSystemDefault = true;

    public LocaleSettings()
    {
        SetDefaultLocale();
    }

    public void SetDefaultLocale()
    {
        CultureInfo currentCulture = Thread.CurrentThread.CurrentCulture;
        var locale = currentCulture.Name switch
        {
            "lt-LT" => LocaleType.LT_LT,
            _ => LocaleType.EN_US
        };
        CurrentLocale = locale;
        IsUsingSystemDefault = true;
    }

    public string GetSystemDefaultLocale()
    {
        CultureInfo currentCulture = Thread.CurrentThread.CurrentCulture;
        return currentCulture.Name;
    }

    public LocaleType GetCurrentLocale()
    {
        return CurrentLocale;
    }

    public void SetLocale(LocaleType locale)
    {
        IsUsingSystemDefault = false;
        CurrentLocale = locale;
    }

    public string DecimalSeperator
    {
        get => CurrentLocale switch
        {
            LocaleType.EN_US => ".",
            LocaleType.LT_LT => ",",
            _ => throw new UnreachableException()
        };
    }

    public string DelimiterSeperator
    {
        get => CurrentLocale switch
        {
            LocaleType.EN_US => ",",
            LocaleType.LT_LT => ";",
            _ => throw new UnreachableException()
        };
    }

    // TODO: Figure this out, since we can have only one seperator
    // (we also need '\u00A0' for Lithuanian).
    public string ThousandsSeperator
    {
        get => CurrentLocale switch
        {
            LocaleType.EN_US => ",",
            LocaleType.LT_LT => " ",
            _ => throw new UnreachableException()
        };
    }

    public string ArgumentSeperator
    {
        get => CurrentLocale switch
        {
            LocaleType.EN_US => ",",
            LocaleType.LT_LT => ";",
            _ => throw new UnreachableException()
        };
    }

    public string ShortDate
    {
        get => CurrentLocale switch
        {
            LocaleType.EN_US => "M/d/yyyy",
            LocaleType.LT_LT => "yyyy-MM-dd",
            _ => throw new UnreachableException()
        };
    }

    public CurrencyType DefaultCurrency
    {
        get => CurrentLocale switch
        {
            LocaleType.EN_US => CurrencyType.USD,
            LocaleType.LT_LT => CurrencyType.EUR,
            _ => throw new UnreachableException()
        };
    }
}
