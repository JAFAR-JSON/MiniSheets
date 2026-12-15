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
    private readonly AppSettings _appSettings;

    public LocaleType CurrentLocale
    {
        get => _appSettings.Locale;
        set
        {
            _appSettings.Locale = value;
        }
    }
    public bool IsUsingSystemDefault = true;

    public LocaleSettings(AppSettings appSettings)
    {
        _appSettings = appSettings;
    }

    public void SetDefaultLocale()
    {
        CurrentLocale = AppSettings.GetSystemDefaultLocale();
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
