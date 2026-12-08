using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Layout;
using MiniSheets.UI.Models;
using Avalonia.Threading;

namespace MiniSheets.UI;

public class StatusBar : Border
{
    private readonly TextBlock _statusLabel;
    private readonly TextBlock _localeLabel;
    private readonly DispatcherTimer _timer;
    
    public StatusBar(string defaultLocale)
    {
        Height = 30;
        MinHeight = 30;
        Padding = new Thickness(8);
        Background = new SolidColorBrush(Color.Parse("#f3f4f6"));
        BorderBrush = new SolidColorBrush(Color.Parse("#aca3a370"));
        BorderThickness = new Thickness(0, 1, 0, 0);
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;

        _statusLabel = CreateStatusLabel(StatusBarEnum.Ready.ToString(), 0);
        _localeLabel = CreateStatusLabel(defaultLocale, 1);

        Child = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Children =
            {
                _statusLabel,
                _localeLabel
            }
        };

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(5)
        };

        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            _statusLabel.Text = StatusBarEnum.Ready.ToString();
        };
    }

    private TextBlock CreateStatusLabel(string text, int column)
    {
        var label = new TextBlock
        {
            Text = text,
            Foreground = new SolidColorBrush(Color.Parse("#1f2937")),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = column == 0
                ? HorizontalAlignment.Left
                : HorizontalAlignment.Right
        };
        Grid.SetColumn(label, column);
        return label;
    }

    public void SetStatusText(string text)
    {
        if (Enum.TryParse<StatusBarEnum>(text, true, out var result) &&
            Enum.IsDefined(result))
        {
            _timer.Stop();
            _statusLabel.Text = result.ToString();
        }
        else
        {
            _timer.Stop();
            _statusLabel.Text = text;
            _timer.Start();
        }
    }

    public void SetLocaleText(string text)
    {
        _localeLabel.Text = text;
    }
}