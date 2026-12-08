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

    public MessageBox(MessageBoxEnum message, string fileName)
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

        var panel = new StackPanel
        {
            Margin = new Thickness(15, 15, 15, 10)
        };
        panel.Children.Add(_textBlock);
        panel.Children.Add(_buttonPanel);

        Content = panel;

        SetMessage(message, fileName);
    }

    private void SetMessage(MessageBoxEnum message, string fileName)
    {
        switch (message)
        {
            case MessageBoxEnum.UnsavedChanges:
                Title = "MiniSheets";
                _textBlock.Text = $"Save changes to \"{fileName}\" before closing?";
                AddButton("Save").IsDefault = true;
                AddButton("Don't save");
                AddButton("Cancel").IsCancel = true;
                break;
        }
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
