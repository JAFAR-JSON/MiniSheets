using MiniSheets.Platform;
using MiniSheets.Core.Model;
using System.Text.Json;

namespace MiniSheets.State;

public class SettingsService
{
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
        try
        {
            string text = FileService.Load(_logFullPath);

            if (JsonSerializer.Deserialize<AppSettings>(text) is not AppSettings settings)
                settings = new AppSettings();

            return settings;
        }
        catch (IOException)
        {
            new Logger().Log(LoggerErrorLevel.WARN, "Missing or invalid settings.json replaced by defaults");
            var appSettings = new AppSettings();
            Save(appSettings);
            return appSettings;
        }
        catch (JsonException)
        {
            new Logger().Log(LoggerErrorLevel.WARN, "Invalid settings.json replaced by defaults");
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            var text = JsonSerializer.Serialize(settings);
            FileService.Save(_logFullPath, text);
        }
        catch (NotSupportedException e)
        {
            throw new IOException(e.Message, e);
        }
    }
}
