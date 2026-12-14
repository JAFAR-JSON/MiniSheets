using Avalonia;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using MiniSheets.Platform;
using MiniSheets.UI;

namespace MiniSheets;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += LogUnhandled;

        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        finally
        {
            new Logger().Log(LoggerErrorLevel.INFO, "Exit");
        }
    }

    private static void LogUnhandled(object sender, UnhandledExceptionEventArgs eventArgs)
    {
        Exception exception = eventArgs.ExceptionObject as Exception;
        if (exception == null)
            return;

        new Logger().Log(LoggerErrorLevel.ERROR, exception.Message, exception);
    }

    private static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
    }
}

internal sealed class App : Application
{
    public App()
    {
        RequestedThemeVariant = ThemeVariant.Light;
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
