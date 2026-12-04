using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace MiniSheets.UI;

public class UnsavedChangesScreen : Window
{
    public UnsavedChangesScreen(string fileName)
    {
        Title = "MiniSheets";
        Width = 380;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        CanMinimize = false;
        CanMaximize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var textBlock = new TextBlock
        {
            Text = $"Save changes to \"{fileName}\" before closing?",
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 20)
        };

        var panel = new StackPanel
        {
            Margin = new Thickness(15, 15, 15, 10)
        };
        panel.Children.Add(textBlock);
        panel.Children.Add(CreateButtonPanel());

        Content = panel;
    }

    private StackPanel CreateButtonPanel()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };

        var saveButton = CreateButton("Save");
        saveButton.IsDefault = true;
        saveButton.Click += (_, _) => Close("Save");

        var dontSaveButton = CreateButton("Don't save");
        dontSaveButton.Click += (_, _) => Close("DontSave");

        // Closing without a result counts as Cancel
        var cancelButton = CreateButton("Cancel");
        cancelButton.IsCancel = true;
        cancelButton.Click += (_, _) => Close();

        panel.Children.Add(saveButton);
        panel.Children.Add(dontSaveButton);
        panel.Children.Add(cancelButton);

        return panel;
    }

    private static Button CreateButton(string text)
    {
        return new Button
        {
            Content = text,
            MinWidth = 48,
            Height = 25,
            FontSize = 12,
            Padding = new Thickness(10, 2)
        };
    }
}
