using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using MiniSheets.Core.Model;

namespace MiniSheets.UI;

public sealed class ToolBar : Border
{
    public event EventHandler? CopyButtonClicked;
    public event EventHandler? PasteButtonClicked;
    public event EventHandler? CutButtonClicked;
    public event EventHandler? UndoButtonClicked;
    public event EventHandler? RedoButtonClicked;
    public event EventHandler? IncreaseDecimalsClicked;
    public event EventHandler? DecreaseDecimalsClicked;
    public event EventHandler<CurrencySelectedEventArgs>? CurrencySelected;

    public event EventHandler? NewClicked;
    public event EventHandler? OpenClicked;
    public event EventHandler? SaveClicked;

    public ToolBar()
    {
        Padding = new Thickness(8, 8, 10, 8);

        Child = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                CreateToolButton("New"),
                CreateToolButton("Open"),
                CreateToolButton("Save"),
                new Separator
                {
                    Height = 30,
                    Width = 1,
                    Background = new SolidColorBrush(Color.Parse("#aca3a370")),
                    Margin = new Thickness(0),
                    Padding = new Thickness(2, 4)
                },
                CreateToolButton("Undo"),
                CreateToolButton("Redo"),
                new Separator
                {
                    Height = 30,
                    Width = 1,
                    Background = new SolidColorBrush(Color.Parse("#aca3a370")),
                    Margin = new Thickness(0),
                    Padding = new Thickness(2, 4)
                },
                CreateToolButton("Cut"),
                CreateToolButton("Copy"),
                CreateToolButton("Paste"),
                new Separator
                {
                    Height = 30,
                    Width = 1,
                    Background = new SolidColorBrush(Color.Parse("#aca3a370")),
                    Margin = new Thickness(0),
                    Padding = new Thickness(2, 4)
                },
                CreateToolButton("Fill"),
                CreateToolButton("Text"),
                new Separator
                {
                    Height = 30,
                    Width = 1,
                    Background = new SolidColorBrush(Color.Parse("#aca3a370")),
                    Margin = new Thickness(0),
                    Padding = new Thickness(2, 4)
                },
                CreateCurrencyComboBox(),
                CreateToolButton(".00+"),
                CreateToolButton(".00-")
            }
        };
    }

    private Button CreateToolButton(string title)
    {
        var button = new Button
        {
            Height = 30,
            Width = 54,
            Content = title,
            Background = new SolidColorBrush(Color.Parse("#e5e7eb")),
            BorderBrush = new SolidColorBrush(Color.Parse("#b8bec8")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(2),
            Foreground = new SolidColorBrush(Color.Parse("#1f2937")),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
        };

        if (title == "Copy")
        {
            button.Click += (_, _) => CopyButtonClicked?.Invoke(this, EventArgs.Empty);
        }
        else if (title == "Paste")
        {
            button.Click += (_, _) => PasteButtonClicked?.Invoke(this, EventArgs.Empty);
        }
        else if (title == "Cut")
        {
            button.Click += (_, _) => CutButtonClicked?.Invoke(this, EventArgs.Empty);
        }
        else if (title == "New")
        {
            button.Click += (_, _) => NewClicked?.Invoke(this, EventArgs.Empty);
        }
        else if (title == "Open")
        {
            button.Click += (_, _) => OpenClicked?.Invoke(this, EventArgs.Empty);
        }
        else if (title == "Save")
        {
            button.Click += (_, _) => SaveClicked?.Invoke(this, EventArgs.Empty);
        }
        else if (title == "Undo")
        {
            button.Click += (_, _) => UndoButtonClicked?.Invoke(this, EventArgs.Empty);
        }
        else if (title == "Redo")
        {
            button.Click += (_, _) => RedoButtonClicked?.Invoke(this, EventArgs.Empty);
        }
        else if (title == ".00+")
        {
            button.Click += (_, _) => IncreaseDecimalsClicked?.Invoke(this, EventArgs.Empty);
        }
        else if (title == ".00-")
        {
            button.Click += (_, _) => DecreaseDecimalsClicked?.Invoke(this, EventArgs.Empty);
        }

        return button;
    }

    private ComboBox CreateCurrencyComboBox()
    {
        var comboBox = new ComboBox
        {
            Width = 120,
            Height = 30,
            ItemsSource = new[] { "Default" }
                .Concat(Enum.GetValues<CurrencyType>()
                .Select(currencyType => currencyType.ToCurrencyCode())),
            PlaceholderText = "Currency",

            Background = Brushes.Transparent,
            BorderBrush = new SolidColorBrush(Color.Parse("#6a6c7070")),
            BorderThickness = new Thickness(1),

            Foreground = new SolidColorBrush(Color.Parse("#1f2937")),
            CornerRadius = new CornerRadius(3),

            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,

            Padding = new Thickness(4, 2),
        };

        comboBox.SelectionChanged += (_, e)
            =>
            {
                if (comboBox.SelectedItem is string selectedItem)
                    CurrencySelected?.Invoke(this, new CurrencySelectedEventArgs(selectedItem));
            };

        return comboBox;
    }
}
