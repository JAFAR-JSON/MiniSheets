using System.Runtime.InteropServices;
using System.Diagnostics;

namespace MiniSheets.Platform;

/// <summary>
/// I know we're choosing not to support any OS that is not Windows,
/// but I want to be able to develop things on Linux.
/// </summary>
public class Logger
{
    private bool _isWindows =
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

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

            return Path.Combine(basePath, "MiniSheets/", "logs/");
        }
    }

    private string _logFilename
    {
        get
        {
            string filename = "minisheets.log";
            int i = 0;

            try
            {
                while (GetFileSize(filename) > 1024 * 1024)
                {
                    ++i;
                    filename = $"minisheets.{i}.log";
                }
            }
            catch (FileNotFoundException) { }

            return filename;
        }
    }

    private string _logFullPath
    {
        get => _logDirectoryPath + _logFilename;
    }

    public void Log(LoggerErrorLevel errorLevel, string message)
        => Log(errorLevel, message, null);

    public void Log(LoggerErrorLevel errorLevel, string message, Exception? e)
    {
        try
        {
            Directory.CreateDirectory(_logDirectoryPath);

            using (var writer = File.AppendText(_logFullPath))
            {

                string timestamp = DateTime.UtcNow.ToString("O");
                string componentName = new StackFrame(1).GetMethod()
                    ?.DeclaringType
                    ?.FullName ?? "[ComponentNameNotFound]";

                writer.WriteLine
                    ($"{timestamp} {errorLevel.ToString()} {componentName} {message}");

                if (e is not null && e.StackTrace is {} stackTrace)
                {
                    string[] lines = stackTrace.Split("\n");
                    foreach (var line in lines)
                    {
                        writer.WriteLine($"\t" + line);
                    }
                }
            }
        }
        catch (Exception)
        {
            // The log failure should not stop the program from logging steps.
        }
    }

    private long GetFileSize(string filename)
    {
        FileInfo file = new FileInfo(_logDirectoryPath + filename);

        if (!file.Exists)
        {
            throw new FileNotFoundException(filename);
        }

        return file.Length;
    }
}
