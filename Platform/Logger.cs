using System.Runtime.InteropServices;
using System.Diagnostics;

namespace MiniSheets.Platform;

/// <summary>
/// I know we're choosing not to support any OS that is not Windows,
/// but I want to be able to develop things on Linux.
/// </summary>
public static class Logger
{
    private static bool _isWindows =
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    /// <summary>
    /// This isn't necessary, but I'm developing on Linux, so I want this.
    /// </summary>
    private static string _logDirectoryPath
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

    private static string _logFilename
    {
        get
        {
            string filename = "minisheets.log";

            try
            {
                if (GetFileSize(_logDirectoryPath + filename) >= 1024 * 1024)
                    File.Move(
                        _logDirectoryPath + filename,
                        _logDirectoryPath + "minisheets.1.log",
                        overwrite: true);
            }
            catch (FileNotFoundException) { }

            return filename;
        }
    }

    private static string _logFullPath
    {
        get => _logDirectoryPath + _logFilename;
    }

    public static void Log(LoggerErrorLevel errorLevel, string message)
        => Log(errorLevel, message, null);

    public static void Log(LoggerErrorLevel errorLevel, string message, Exception? e)
    {
        try
        {
            Directory.CreateDirectory(_logDirectoryPath);

            using (var writer = File.AppendText(_logFullPath))
            {

                string timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");
                string text = message.Replace("\r", " ").Replace("\n", " ");

                Type? type = new StackFrame(1).GetMethod()?.DeclaringType;
                if (type == typeof(Logger))
                    type = new StackFrame(2).GetMethod()?.DeclaringType;
                while (type != null && type.Name.StartsWith("<"))
                    type = type.DeclaringType;
                string componentName = type?.Name ?? "[ComponentNameNotFound]";

                writer.WriteLine
                    ($"{timestamp} {errorLevel.ToString()} {componentName} {text}");

                if (e is not null && e.StackTrace is {} stackTrace)
                {
                    string[] lines = stackTrace.Split("\n");
                    foreach (var line in lines)
                    {
                        if (line.Trim().Length == 0)
                            continue;
                        writer.WriteLine("    " + line.Trim());
                    }
                }
            }
        }
        catch (Exception)
        {
            // The log failure should not stop the program from logging steps, so it is ignored.
        }
    }

    public static string OsError(Exception exception)
        => $"{exception.HResult} {exception.Message}";

    private static long GetFileSize(string filename)
    {
        FileInfo file = new FileInfo(filename);

        if (!file.Exists)
        {
            throw new FileNotFoundException(filename);
        }

        return file.Length;
    }
}
