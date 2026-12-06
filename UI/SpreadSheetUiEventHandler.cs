using System.Text;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using MiniSheets.Core.Model;
using MiniSheets.IO;
using MiniSheets.UI;

namespace MiniSheets.State;

// Class to handle ui events like clicking cells, changing content, chaging formula content, applying borders
public class SpreadSheetUiEventHandler
{
    private readonly GridView _gridView;
    private readonly FormulaBar _formulaBar;
    private readonly ToolBar _toolBar;
    private readonly MenuBar _menuBar;
    private readonly StatusBar _statusBar;
    private readonly Workbook _workbook;
    private readonly FileService _fileService = new();
    private string? _filePath;
    private bool _isDirty;
    private bool _closeConfirmed;

    public SpreadSheetUiEventHandler(Workbook workbook, GridView gridView, FormulaBar formulaBar, MenuBar menuBar, ToolBar toolBar, StatusBar statusBar)
    {
        _workbook = workbook;
        _gridView = gridView;
        _formulaBar = formulaBar;
        _toolBar = toolBar;
        _menuBar = menuBar;
        _statusBar = statusBar;

        // Subscribe to events
        _formulaBar.ChangeGridCellContent += UpdateSelectedCellContent;
        _formulaBar.EnterPressed += MoveDownToNextCell;
        _formulaBar.GoToCell += SendGridToCell;
        _formulaBar.StatusTextChanged += ChangeStatusBarText;
        _formulaBar.FocusOnCellGrid += FocusOnCellGrid;
        // When the selected cell changes, update both formula-bar fields
        _gridView.SelectedCellChanged += UpdateFormulaBar;
        _gridView.StatusTextChanged += ChangeStatusBarText;
        _gridView.CellContentChanged += MarkDirty;
        // When the "Borders" menu item is clicked, apply a border to the selected cell in the grid view
        _menuBar.BordersClicked += ApplyBorderToSelectedCell;
        _menuBar.CopyButtonClicked += CopySelectedCellContent;
        _menuBar.PasteButtonClicked += PasteIntoSelectedCell;
        _menuBar.CutButtonClicked += CutSelectedCellContent;
        _menuBar.ExportCsvClicked += ExportCsvClicked;
        _menuBar.ImportCsvClicked += ImportCsvClicked;
        _menuBar.NewClicked += NewClicked;
        _menuBar.OpenClicked += OpenClicked;
        _menuBar.SaveClicked += SaveClicked;
        _menuBar.SaveAsClicked += SaveAsClicked;
        _menuBar.ExitClicked += ExitClicked;

       

        _toolBar.CopyButtonClicked += CopySelectedCellContent;
        _toolBar.PasteButtonClicked += PasteIntoSelectedCell;
        _toolBar.CutButtonClicked += CutSelectedCellContent;
    }


    private void FocusOnCellGrid(object? sender, EventArgs e)
    {
        _gridView.CellClicked();
    }

    private void UpdateSelectedCellContent(object? sender, string text)
    {
        _gridView.UpdateRawCellContent(text);
    }

    private void UpdateFormulaBar(object? sender, (string cellName, string text) e)
    {
        _formulaBar.SetSelectedCell(e.cellName, e.text);
    }

    private void ApplyBorderToSelectedCell(object? sender, EventArgs e)
    {
        _gridView.ApplyBorderToSelectedCell();
    }

    private void MoveDownToNextCell(object? sender, string text)
    {
        _gridView.UpdateSelectedCellContent(text);
        _gridView.MoveDownToNextCell();
    }

    private void SendGridToCell(object? sender, (string columnName, string rowName) e)
    {
        _gridView.GoToCell(e.columnName, e.rowName);
    }

    private void CopySelectedCellContent(object? sender, EventArgs e)
    {
        _ = _gridView.CopySelectedCellToClipboardAsync();
    }

    private void PasteIntoSelectedCell(object? sender, EventArgs e)
    {
        _ = _gridView.PasteIntoSelectedCellAsync();
    }

    private void CutSelectedCellContent(object? sender, EventArgs e)
    {
        _ = _gridView.CutSelectedCellAsync();
    }

    private void ChangeStatusBarText(object? sender, string text)
    {
        _statusBar.SetStatusText(text);
    }

    private void ExportCsvClicked(object? sender, EventArgs e)
    {
        var exportCSVScreen = new ExportCSVScreen();
        exportCSVScreen.Show();
    }

    private async void ImportCsvClicked(object? sender, EventArgs e)
    {
        var csvReader = new CsvReader();
        var filePath = await csvReader.PickCsvFile();
        if (filePath == null)
            return;

        csvReader.ReadCsv(filePath);

        var importCSVScreen = new ImportCSVScreen(csvReader, _gridView);
        importCSVScreen.Show();
    }

    private async void NewClicked(object? sender, EventArgs e)
    {
        if (!await CheckUnsavedChanges())
            return;

        _gridView.LoadSheet(new Sheet("Sheet1"));
        _filePath = null;
        _isDirty = false;
        UpdateTitle();
    }

    private async void OpenClicked(object? sender, EventArgs e)
    {
        if (!await CheckUnsavedChanges())
            return;

        var path = await PickOpenFile();
        if (path == null)
            return;

        try
        {
            var workbook = _fileService.Open(path);
            _gridView.LoadSheet(workbook.Sheet);
            _filePath = path;
            _isDirty = false;
            UpdateTitle();
            _statusBar.SetStatusText("Opened");
        }
        catch (Exception)
        {
            _statusBar.SetStatusText("Could not open the file");
        }
    }

    private void SaveClicked(object? sender, EventArgs e)
    {
        if (_filePath == null)
        {
            SaveAsClicked(sender, e);
            return;
        }

        SaveToFile();
    }

    private async void SaveAsClicked(object? sender, EventArgs e)
    {
        var path = await PickSaveFile();
        if (path == null)
            return;

        _filePath = path;
        SaveToFile();
    }

    private void SaveToFile()
    {
        try
        {
            _fileService.Save(_workbook, _filePath!);
            _isDirty = false;
            UpdateTitle();
            _statusBar.SetStatusText("Saved");
        }
        catch (Exception)
        {
            _statusBar.SetStatusText("Could not save the file");
        }
    }

    private void ExitClicked(object? sender, EventArgs e)
    {
        if (TopLevel.GetTopLevel(_gridView) is Window window)
            window.Close();
    }

    internal async void WindowClosing(object? sender, WindowClosingEventArgs e)
    {
        _gridView.FinishEditing();

        if (_closeConfirmed || !_isDirty)
            return;

        // Closing cant wait for the dialog
        e.Cancel = true;

        if (!await CheckUnsavedChanges())
            return;

        _closeConfirmed = true;
        ExitClicked(sender, e);
    }

    // If the user cancelled it will return false
    private async Task<bool> CheckUnsavedChanges()
    {
        if (!_isDirty)
            return true;

        if (TopLevel.GetTopLevel(_gridView) is not Window window)
            return true;

        var fileName = _filePath == null ? "Untitled" : Path.GetFileName(_filePath);
        var result = await new UnsavedChangesScreen(fileName).ShowDialog<string?>(window);

        if (result == "Save")
        {
            if (_filePath == null)
            {
                var path = await PickSaveFile();
                if (path == null)
                    return false;

                _filePath = path;
            }

            SaveToFile();
            return !_isDirty;
        }

        return result == "DontSave";
    }

    private void MarkDirty(object? sender, EventArgs e)
    {
        _isDirty = true;
        UpdateTitle();
    }

    private void UpdateTitle()
    {
        if (TopLevel.GetTopLevel(_gridView) is not Window window)
            return;

        var fileName = _filePath == null ? "Untitled" : Path.GetFileName(_filePath);
        window.Title = "MiniSheets - " + fileName + (_isDirty ? "*" : "");
    }

    private async Task<string?> PickSaveFile()
    {
        var topLevel = TopLevel.GetTopLevel(_gridView);
        if (topLevel == null)
            return null;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save as",
            DefaultExtension = "msheet",
            SuggestedFileName = "Untitled",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("MiniSheets files") { Patterns = new[] { "*.msheet" } }
            }
        });

        return file?.TryGetLocalPath();
    }

    private async Task<string?> PickOpenFile()
    {
        var topLevel = TopLevel.GetTopLevel(_gridView);
        if (topLevel == null)
            return null;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("MiniSheets files") { Patterns = new[] { "*.msheet" } }
            }
        });

        if (files.Count == 0)
            return null;

        return files[0].TryGetLocalPath();
    }
}
