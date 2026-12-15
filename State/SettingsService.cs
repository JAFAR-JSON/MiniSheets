using MiniSheets.Platform;
using MiniSheets.Core.Model;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace MiniSheets.State;

public class SettingsService
{
    /// <summary>
    /// Copied this from WorkbookSerializer.
    /// </summary>
    // private static readonly AppSettingsJsonContext _jsonContext = new
    // (
    //     new JsonSerializerOptions
    //     {
    //         PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    //         DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    //         WriteIndented = true,
    //         NewLine = "\n",
    //         Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    //     }
    // );

    private readonly AppSettingsJsonContext _jsonContext;

    public SettingsService()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = true,
            NewLine = "\n",
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        options.Converters.Add(new JsonStringEnumConverter<LocaleType>());

        _jsonContext = new AppSettingsJsonContext(options);
    }

    /// <summary>
    /// This isn't necessary, but I'm developing on Linux, so I want this.
    /// </summary>
    private string _logDirectoryPath 
    {
        get
        {
            string basePath = "";

            if (OperatingSystem.IsWindows())
            {
                basePath = Environment.GetFolderPath
                    (Environment.SpecialFolder.LocalApplicationData);
            }
            else if (OperatingSystem.IsLinux())
            {
                basePath = Environment.GetEnvironmentVariable
                    ("XDG_STATE_HOME") ?? "";

                if (string.IsNullOrEmpty(basePath))
                    basePath = Path.Combine
                        (
                             Environment.GetFolderPath
                                (Environment.SpecialFolder.UserProfile),
                             ".local",
                             "state"
                        );
            }

            return Path.Combine(basePath, "MiniSheets/");
        }
    }

    private string _logFilename => "settings.json";

    private string _logFullPath
    {
        get => _logDirectoryPath + _logFilename;
    }

    public AppSettings Load()
    {
        AppSettings settings = new AppSettings();

        try
        {
            string text = FileService.Load(_logFullPath);

            if (JsonSerializer.Deserialize<AppSettings>(text, _jsonContext.AppSettings) is AppSettings appSettings)
                settings = appSettings;
            else
            {
                new Logger().Log(LoggerErrorLevel.WARN, "Invalid settings.json replaced by defaults");
                Save(settings);
            }
        }
        catch (IOException)
        {
            new Logger().Log(LoggerErrorLevel.WARN, "Missing or invalid settings.json replaced by defaults");
            Save(settings);
        }
        catch (JsonException)
        {
            new Logger().Log(LoggerErrorLevel.WARN, "Invalid settings.json replaced by defaults");
            Save(settings);
        }

        return settings;
    }

    public void Save(AppSettings settings)
    {
        try
        {
            var text = JsonSerializer.Serialize
                (settings, _jsonContext.AppSettings);
            FileService.Save(_logFullPath, text);
        }
        catch (NotSupportedException e)
        {
            throw new IOException(e.Message, e);
        }
    }
}
