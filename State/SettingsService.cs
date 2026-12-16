using MiniSheets.Platform;
using MiniSheets.Core.Model;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MiniSheets.State;

public class SettingsService
{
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
    private string _directoryPath 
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

    private string _filename => "settings.json";

    private string _fullPath
    {
        get => _directoryPath + _filename;
    }

    public AppSettings Load()
    {
        AppSettings settings = new AppSettings();

        try
        {
            string text = FileService.Load(_fullPath);

            if (JsonSerializer.Deserialize<AppSettings>(text, _jsonContext.AppSettings) is AppSettings appSettings)
                settings = appSettings;
            else
            {
                Logger.Log(LoggerErrorLevel.WARN, "Invalid settings.json replaced by defaults");
                Save(settings);
            }
        }
        catch (IOException)
        {
            Logger.Log(LoggerErrorLevel.WARN, "Missing or invalid settings.json replaced by defaults");
            Save(settings);
        }
        catch (JsonException)
        {
            Logger.Log(LoggerErrorLevel.WARN, "Invalid settings.json replaced by defaults");
            Save(settings);
        }

        return settings;
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(_directoryPath);

        try
        {
            var text = JsonSerializer.Serialize
                (settings, _jsonContext.AppSettings);
            FileService.Save(_fullPath, text);
        }
        catch (NotSupportedException e)
        {
            throw new IOException(e.Message, e);
        }
    }
}
