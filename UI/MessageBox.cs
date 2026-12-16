using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using MiniSheets.UI.Models;

namespace MiniSheets.UI;

public class MessageBox : Window
{
    private readonly TextBlock _textBlock;
    private readonly StackPanel _buttonPanel;
    private readonly Border _icon;

    public MessageBox(MessageBoxEnum message, string fileName, string? detail = null)
    {
        Width = 380;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        CanMinimize = false;
        CanMaximize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _textBlock = new TextBlock
        {
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 20)
        };

        _buttonPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };

        _icon = new Border
        {
            Width = 28,
            Height = 28,
            CornerRadius = new CornerRadius(14),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 0, 12, 0)
        };

        var textPanel = new DockPanel();
        textPanel.Children.Add(_icon);
        textPanel.Children.Add(_textBlock);

        var panel = new StackPanel
        {
            Margin = new Thickness(15, 15, 15, 10)
        };
        panel.Children.Add(textPanel);
        panel.Children.Add(_buttonPanel);

        Content = panel;

        SetMessage(message, fileName, detail ?? "");
    }

    private void SetMessage(MessageBoxEnum message, string fileName, string detail)
    {
        switch (message)
        {
            case MessageBoxEnum.UnsavedChanges:
                Title = "MiniSheets";
                _textBlock.Text = $"Save changes to \"{fileName}\" before closing?";
                SetIcon("?", "#0070C0");
                AddButton("Save").IsDefault = true;
                AddButton("Don't save");
                AddButton("Cancel").IsCancel = true;
                break;

            case MessageBoxEnum.SaveFailed:
                Title = "Save failed";
                _textBlock.Text = $"Could not save \"{fileName}\". {detail}\nThe file on disk was not changed.";
                AddOkButton();
                break;

            case MessageBoxEnum.ExportFailed:
                Title = "Export CSV";
                _textBlock.Text = $"Could not export to \"{fileName}\". {detail}";
                AddOkButton();
                break;

            case MessageBoxEnum.InvalidWorkbook:
                Title = "Cannot open file";
                _textBlock.Text = $"\"{fileName}\" is not a valid MiniSheets workbook.";
                AddOkButton();
                break;

            case MessageBoxEnum.NewerVersion:
                Title = "Cannot open file";
                _textBlock.Text = $"\"{fileName}\" was saved by a newer version of MiniSheets.";
                AddOkButton();
                break;

            case MessageBoxEnum.ReadFailed:
                Title = "Cannot open file";
                _textBlock.Text = $"Could not read \"{fileName}\". {detail}";
                AddOkButton();
                break;

            case MessageBoxEnum.ImportCut:
                Title = "Import CSV";
                _textBlock.Text = $"Only the first 10 000 rows and 702 columns of \"{fileName}\" were imported.";
                AddOkButton();
                break;

            case MessageBoxEnum.ImportReadFailed:
                Title = "Import CSV";
                _textBlock.Text = $"Could not read \"{fileName}\" as UTF-8 text. {detail}";
                AddOkButton();
                break;
        }
    }

    private void AddOkButton()
    {
        var button = AddButton("OK");
        button.IsDefault = true;
        button.IsCancel = true;
    }

    private void SetIcon(string symbol, string colour)
    {
        _icon.Background = new SolidColorBrush(Color.Parse(colour));
        _icon.Child = new TextBlock
        {
            Text = symbol,
            FontSize = 16,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    // Returns the button text as result
    private Button AddButton(string text)
    {
        var button = new Button
        {
            Content = text,
            MinWidth = 48,
            Height = 25,
            FontSize = 12,
            Padding = new Thickness(10, 2)
        };
        button.Click += (_, _) => Close(text);
        _buttonPanel.Children.Add(button);

        return button;
    }
}
