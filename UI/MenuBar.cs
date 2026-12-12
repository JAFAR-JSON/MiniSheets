using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using MiniSheets.UI.Models;

namespace MiniSheets.UI;

public sealed class MenuBar : Border
{
    public event EventHandler? BordersClicked;
    public event EventHandler? FillClicked;
    public event EventHandler? TextColourClicked;

    public event EventHandler? UndoButtonClicked;
    public event EventHandler? RedoButtonClicked;
    public event EventHandler? CopyButtonClicked;
    public event EventHandler? PasteButtonClicked;
    public event EventHandler? CutButtonClicked;

    public event EventHandler? ExportCsvClicked;
    public event EventHandler? ImportCsvClicked;

    public event EventHandler? NewClicked;
    public event EventHandler? OpenClicked;
    public event EventHandler? SaveClicked;
    public event EventHandler? SaveAsClicked;
    public event EventHandler? SettingsClicked;
    public event EventHandler? ExitClicked;

    private readonly Dictionary<string, EditActionsEnum> _editActions = new()
    {
        ["Undo"] = EditActionsEnum.Undo,
        ["Redo"] = EditActionsEnum.Redo,
        ["Copy"] = EditActionsEnum.Copy,
        ["Paste"] = EditActionsEnum.Paste,
        ["Cut"] = EditActionsEnum.Cut
    };

    private readonly Dictionary<string, FileActionsEnum> _fileActions = new()
    {
        ["New"] = FileActionsEnum.New,
        ["Open"] = FileActionsEnum.Open,
        ["Save"] = FileActionsEnum.Save,
        ["Save As"] = FileActionsEnum.SaveAs,
        ["Import CSV"] = FileActionsEnum.ImportCSV,
        ["Export CSV"] = FileActionsEnum.ExportCSV,
        ["Settings"] = FileActionsEnum.Settings,
        ["Exit"] = FileActionsEnum.Exit
    };

    public MenuBar()
    {
        Padding = new Thickness(6, 2);

        Child = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children =
            {
                CreateMenuButton("File", "New", "Open", "Save", "Save As", "Import CSV", "Export CSV", "Settings", "Exit"),
                CreateMenuButton("Edit", "Undo", "Redo", "Cut", "Copy", "Paste"),
                CreateMenuButton("Format", "Fill colour", "Text colour", "Increase decimals", "Decrease decimals", "Borders"),
            }
        };
    }

    private Button CreateMenuButton(string title, params string[] items)
    {
        var menu = new MenuFlyout();

        var index = 0;
        foreach (var item in items)
        {
            var menuItem = new MenuItem
            {
                Header = item
            };

            if (item == "Borders")
            {
                menuItem.Click += (_, _) => BordersClicked?.Invoke(this, EventArgs.Empty);
            }
            else if (item == "Fill colour")
            {
                menuItem.Click += (_, _) => FillClicked?.Invoke(this, EventArgs.Empty);
            }
            else if (item == "Text colour")
            {
                menuItem.Click += (_, _) => TextColourClicked?.Invoke(this, EventArgs.Empty);
            }
            else if (_editActions.ContainsKey(item))
            {
                var action = _editActions[item];
                menuItem.Click += (_, _) => HandleEditActions(action);
            }
            else if (_fileActions.ContainsKey(item))
            {
                var action = _fileActions[item];
                menuItem.Click += (_, _) => HandleFileActions(action);
            }

            menu.Items.Add(menuItem);
            index++;
        }

        menu.Placement = PlacementMode.BottomEdgeAlignedLeft;

        return new Button
        {
            Content = title,
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Flyout = menu
        };
    }

    private void HandleEditActions(EditActionsEnum action)
    {
        switch (action)
        {
            case EditActionsEnum.Undo:
                UndoButtonClicked?.Invoke(this, EventArgs.Empty);
                break;

            case EditActionsEnum.Redo:
                RedoButtonClicked?.Invoke(this, EventArgs.Empty);
                break;

            case EditActionsEnum.Copy:
                CopyButtonClicked?.Invoke(this, EventArgs.Empty);
                break;

            case EditActionsEnum.Paste:
                PasteButtonClicked?.Invoke(this, EventArgs.Empty);
                break;

            case EditActionsEnum.Cut:
                CutButtonClicked?.Invoke(this, EventArgs.Empty);
                break;
        }
    }

    private void HandleFileActions(FileActionsEnum action)
    {
        switch (action)
        {
            case FileActionsEnum.ExportCSV:
                ExportCsvClicked?.Invoke(this, EventArgs.Empty);
                break;

            case FileActionsEnum.ImportCSV:
                ImportCsvClicked?.Invoke(this, EventArgs.Empty);
                break;

            case FileActionsEnum.New:
                NewClicked?.Invoke(this, EventArgs.Empty);
                break;

            case FileActionsEnum.Open:
                OpenClicked?.Invoke(this, EventArgs.Empty);
                break;

            case FileActionsEnum.Save:
                SaveClicked?.Invoke(this, EventArgs.Empty);
                break;

            case FileActionsEnum.SaveAs:
                SaveAsClicked?.Invoke(this, EventArgs.Empty);
                break;

            case FileActionsEnum.Settings:
                SettingsClicked?.Invoke(this, EventArgs.Empty);
                break;
                
            case FileActionsEnum.Exit:
                ExitClicked?.Invoke(this, EventArgs.Empty);
                break;
        }
    }
}
