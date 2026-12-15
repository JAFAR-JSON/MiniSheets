using System.Globalization;
using System.Text.Json.Serialization;

namespace MiniSheets.Core.Model;

public class AppSettings
{
    public LocaleType Locale
    {
        get;
        set
        {
            _isUsingSystemDefault = GetSystemDefaultLocale() == value;
            field = value;
        }
    } = GetSystemDefaultLocale();

    public bool AutoSave { get; set; } = false;
    public int AutoSaveMinutes { get; set; } = 5;
    public AppWindow Window { get; set; } = new();

    [JsonIgnore]
    private bool _isUsingSystemDefault = true;
    public bool IsUsingSystemDefault { get => _isUsingSystemDefault; }

    public void SetSystemDefaultLocale()
    {
        Locale = GetSystemDefaultLocale();
    }

    public static string GetSystemDefaultLocaleString()
    {
        CultureInfo currentCulture = Thread.CurrentThread.CurrentCulture;
        return currentCulture.Name;
    }

    public static LocaleType GetSystemDefaultLocale()
        => GetSystemDefaultLocaleString() switch
        {
            "lt-LT" => LocaleType.LT_LT,
            _ => LocaleType.EN_US
        };
}

[JsonSerializable(typeof(AppSettings))]
public partial class AppSettingsJsonContext : JsonSerializerContext;
