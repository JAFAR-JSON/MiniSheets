using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using MiniSheets.Core.Format;
using MiniSheets.Core.Model;
using MiniSheets.State;

namespace MiniSheets.UI;

public class Settings : Window
{
    private readonly AppSettings _appSettings;
    private readonly SettingsService _settingsService;

    private StackPanel _locale;

    private ComboBox? _localeComboBox;
    private TextBlock? _exampleTextBlock;

    public event EventHandler<string>? ChangeLocaleBarText;
    public event EventHandler<string>? RefreshVisibleCells;

    public Settings(AppSettings appSettings, SettingsService settingsService)
    {
        _appSettings = appSettings;
        _settingsService = settingsService;

        Title = "Settings";
        Width = 420;
        Height = 175;

        Icon = null;
        CanMinimize = false;
        CanMaximize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var grid = new Grid
        {
            RowDefinitions = new RowDefinitions
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto }
            }
        };

        _locale = CreateLocaleSettingsPanel();
        var examplePanel = CreateExamplePanel();
        var buttonPanel = CreateButtonPanel();
        Grid.SetRow(_locale, 0);
        Grid.SetRow(examplePanel, 1);
        Grid.SetRow(buttonPanel, 2);
        grid.Children.Add(_locale);
        grid.Children.Add(examplePanel);
        grid.Children.Add(buttonPanel);
        Content = grid;
    }

    private StackPanel CreateLocaleSettingsPanel()
    {
        var localePanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(15, 12, 15, 10),
            Spacing = 10,
            VerticalAlignment = VerticalAlignment.Center
        };

        var localeLabel = new TextBlock
        {
            Text = "Locale ",
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };

        string locale = AppSettings.GetSystemDefaultLocaleString();
        int selectedLocaleIndex = _appSettings.IsUsingSystemDefault
            ? 0
            : _appSettings.Locale switch
            {
                LocaleType.EN_US => 1,
                LocaleType.LT_LT => 2,
                _ => 0
            };

        var localeComboBox = new ComboBox
        {
            ItemsSource = new[]
            {
                $"System default ({locale})",
                "en-US",
                "lt-LT"
            },
            SelectedIndex = selectedLocaleIndex,
            Width = 200,
            VerticalAlignment = VerticalAlignment.Center
        };
        _localeComboBox = localeComboBox;

        _localeComboBox.SelectionChanged += (_, _) => UpdateExampleText();

        localePanel.Children.Add(localeLabel);
        localePanel.Children.Add(localeComboBox);

        return localePanel;
    }

    private void SetLocaleType()
    {
        switch (_localeComboBox?.SelectedIndex)
        {
            case 0:
                _appSettings.SetSystemDefaultLocale();
                ChangeLocaleBarText?.Invoke(this, AppSettings.GetSystemDefaultLocaleString());
                RefreshVisibleCells?.Invoke(this, string.Empty);
                break;
            case 1:
                _appSettings.Locale = LocaleType.EN_US;
                ChangeLocaleBarText?.Invoke(this, FormatLocaleType(LocaleType.EN_US));
                RefreshVisibleCells?.Invoke(this, string.Empty);
                break;
            case 2:
                _appSettings.Locale = LocaleType.LT_LT;
                ChangeLocaleBarText?.Invoke(this, FormatLocaleType(LocaleType.LT_LT));
                RefreshVisibleCells?.Invoke(this, string.Empty);
                break;
            default:
                return;
        }
    }

    private void UpdateExampleText()
    {
        if (_localeComboBox is null || _exampleTextBlock is null)
            return;

        LocaleType? localeType = _localeComboBox.SelectedIndex switch
        {
            0 => AppSettings.GetSystemDefaultLocaleString() == "lt-LT"
                ? LocaleType.LT_LT
                : LocaleType.EN_US,
            1 => LocaleType.EN_US,
            2 => LocaleType.LT_LT,
            _ => null
        };

        if (localeType is LocaleType selectedLocale)
            _exampleTextBlock.Text = GetLocaleExampleText(selectedLocale);
    }

    private static string FormatLocaleType(LocaleType locale)
        => locale switch
        {
            LocaleType.EN_US => "en-US",
            LocaleType.LT_LT => "lt-LT",
            _ => "en-US"
        };


    private StackPanel CreateExamplePanel()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Margin = new Thickness(15, 12, 15, 10),
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };

        var label = new TextBlock
        {
            Text = "Example ",
            FontSize = 12,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };

        var exampleBorder = new Border
        {
            BorderBrush = new SolidColorBrush(Color.Parse("#83878da8")),
            BorderThickness = new Thickness(0.6),
            Padding = new Thickness(8, 4),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Child = new TextBlock
            {
                Text = GetLocaleExampleText(_appSettings.Locale),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Stretch
            }
        };
        _exampleTextBlock = exampleBorder.Child as TextBlock;
        panel.Children.Add(label);
        panel.Children.Add(exampleBorder);
        return panel;
    }

    private string GetLocaleExampleText(LocaleType localeType)
    {
        var number = localeType == LocaleType.EN_US ? "1234.5" : "1234,5";
        var date = localeType == LocaleType.EN_US ? "10/18/2026" : "2026-10-18";
        var currency = localeType == LocaleType.EN_US ? "$1,234.50" : "€1.234,50";
        return $"{number}   {date}   {currency}";
    }

    private StackPanel CreateButtonPanel()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 0, 15, 0)
        };

        var cancelButton = new Button
        {
            Content = "Cancel",
            MinWidth = 48,
            Height = 25,
            FontSize = 12,
            Padding = new Thickness(10, 2)
        };

        cancelButton.Click += (_, _) => Close();

        var saveButton = new Button
        {
            Content = "Save",
            MinWidth = 48,
            Height = 25,
            FontSize = 12,
            Padding = new Thickness(10, 2),
        };

        saveButton.Click += (_, _) =>
        {
            SetLocaleType();

            _settingsService.Save(_appSettings);

            Close();
        };
        panel.Children.Add(cancelButton);
        panel.Children.Add(saveButton);

        return panel;
    }
}
