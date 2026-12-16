using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using MiniSheets.Core.Format;
using MiniSheets.Core.Formula;
using MiniSheets.Platform;
using MiniSheets.Core.Model;
using MiniSheets.State;

namespace MiniSheets.UI;

internal sealed class MainWindow : Window
{
    public MainWindow()
    {
        Title = "MiniSheets - Untitled";
        Width = 1280;
        Height = 800;
        MinWidth = 800;
        MinHeight = 600;

        var menuBar = new MenuBar();
        var formulaBar = new FormulaBar();
        var toolBar = new ToolBar();

        var workbook = new Workbook();
        var sheet = workbook.Sheet;
        var settingsService = new SettingsService();
        var appSettings = settingsService.Load();
        var localeSettings = new LocaleSettings(appSettings);
        var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
        string locale = localeSettings.CurrentLocale == LocaleType.LT_LT ? "lt-LT" : "en-US";
        Logger.Log(LoggerErrorLevel.INFO, $"Started {version} {Environment.OSVersion} {locale}");
        var statusBar = new StatusBar(AppSettings.GetSystemDefaultLocaleString());
        var spreadsheetEngine = new SpreadsheetEngine(workbook, localeSettings);
        var workbookStore = new WorkbookStore(spreadsheetEngine);
        var keyboardHandler = new KeyboardHandler();
        var gridView = new GridView(workbookStore, keyboardHandler);
        var uiHandler = new SpreadSheetUiEventHandler
          (workbookStore, gridView, formulaBar, menuBar, toolBar, statusBar, settingsService, localeSettings, appSettings, keyboardHandler);
        workbookStore.AddSubscriber(uiHandler);
        Closing += uiHandler.WindowClosing;
        KeyDown += uiHandler.WindowKeyDown;

        DockPanel.SetDock(menuBar, Dock.Top);
        DockPanel.SetDock(toolBar, Dock.Top);
        DockPanel.SetDock(formulaBar, Dock.Top);

        var footer = new DockPanel
        {
            [DockPanel.DockProperty] = Dock.Bottom
        };
        footer.Children.Add(new Separator
        {
            [DockPanel.DockProperty] = Dock.Top,
            Height = 1,
            Background = new SolidColorBrush(Color.Parse("#aca3a38e")),
            Margin = new Thickness(0),
            Padding = new Thickness(0)
        });
        footer.Children.Add(new Separator
        {
            [DockPanel.DockProperty] = Dock.Top,
            Height = 1,
            Background = new SolidColorBrush(Color.Parse("#aca3a38e")),
            Margin = new Thickness(0),
            Padding = new Thickness(0)
        });
        footer.Children.Add(statusBar);

        Content = new DockPanel
        {
            LastChildFill = true,
            Children =
            {
                menuBar,
                new Separator
                {
                    [DockPanel.DockProperty] = Dock.Top,
                    Height = 1,
                    Background = new SolidColorBrush(Color.Parse("#aca3a38e")),
                    Margin = new Thickness(0),
                    Padding = new Thickness(0)
                },
                toolBar,
                new Separator
                {
                    [DockPanel.DockProperty] = Dock.Top,
                    Height = 1,
                    Background = new SolidColorBrush(Color.Parse("#aca3a38e")),
                    Margin = new Thickness(0),
                    Padding = new Thickness(0)
                },
                formulaBar,
                footer,
                gridView
            }
        };

    }
}
