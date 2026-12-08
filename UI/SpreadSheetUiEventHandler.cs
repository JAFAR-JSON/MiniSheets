using System.Text;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using MiniSheets.Core.Format;
using MiniSheets.Core.Model;
using MiniSheets.IO;
using MiniSheets.UI;
using MiniSheets.State;

namespace MiniSheets.State;

// Class to handle ui events like clicking cells, changing content, chaging formula content, applying borders
public class SpreadSheetUiEventHandler : ISpreadsheetEventSubscriber
{
    private readonly GridView _gridView;
    private readonly FormulaBar _formulaBar;
    private readonly ToolBar _toolBar;
    private readonly MenuBar _menuBar;
    private readonly StatusBar _statusBar;
    private SpreadsheetProviderService _spreadsheetProviderService;
    private readonly Workbook _workbook;
    private readonly LocaleSettings _localeSettings;
    private Sheet Sheet => _workbook.Sheet;
    private readonly FileService _fileService = new();
    private string? _filePath;

    // TODO: This is not good.
    // The UI should only ever rely on SpreadsheetProviderService rather than on work book,
    // or any other element.
    public SpreadSheetUiEventHandler(SpreadsheetProviderService spreadsheetProviderService, Workbook workbook, GridView gridView, FormulaBar formulaBar, MenuBar menuBar, ToolBar toolBar, StatusBar statusBar, LocaleSettings localeSettings)
    {
        _spreadsheetProviderService = spreadsheetProviderService;
        _workbook = workbook;
        _localeSettings = localeSettings;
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
        _menuBar.SettingsClicked += OpenSettingsScreen;

        _toolBar.CopyButtonClicked += CopySelectedCellContent;
        _toolBar.PasteButtonClicked += PasteIntoSelectedCell;
        _toolBar.CutButtonClicked += CutSelectedCellContent;
        _toolBar.UndoButtonClicked += UndoButtonClicked;
        _toolBar.RedoButtonClicked += RedoButtonClicked;
        _toolBar.IncreaseDecimalsClicked += IncreaseDecimalsClicked;
        _toolBar.DecreaseDecimalsClicked += DecreaseDecimalsClicked;
        _toolBar.CurrencySelected += CurrencySelected;
    }

    private void OpenSettingsScreen(object? sender, EventArgs e)
    {
        var settingsScreen = new Settings(_localeSettings);
        settingsScreen.ChangeLocaleBarText += SetLocaleText;
        settingsScreen.RefreshVisibleCells += RefreshVisibleCells;
        settingsScreen.Show();
    }

    private void UndoButtonClicked(object? sender, EventArgs e)
    {
        _spreadsheetProviderService.Undo();
    }

    private void RedoButtonClicked(object? sender, EventArgs e)
    {
        _spreadsheetProviderService.Redo();
    }

    private void RefreshVisibleCells(object? sender, string text)
    {
        _gridView.RefreshVisibleCells();
    }

    public void Update(SpreadsheetEvent spreadsheetEvent)
    {
        switch (spreadsheetEvent)
        {
            case SpreadsheetEvent.CellsChanged e:
            {
                _gridView.AddDirtyCells(e.Cells);
                _gridView.RefreshVisibleCells();
            }
            break;
            
            default: break;
        }
    }
    
    private void SetLocaleText(object? sender, string text)
    {
        _statusBar.SetLocaleText(text);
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
        var exportCSVScreen = new ExportCSVScreen(Sheet, _localeSettings);
        exportCSVScreen.Show();
        exportCSVScreen.ChangeStatusBarText += ChangeStatusBarText;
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

    private void NewClicked(object? sender, EventArgs e)
    {
        _gridView.LoadSheet(new Sheet("Sheet1"));
        _filePath = null;
    }

    private async void OpenClicked(object? sender, EventArgs e)
    {
        var path = await PickOpenFile();
        if (path == null)
            return;

        try
        {
            var workbook = _fileService.Open(path);
            _gridView.LoadSheet(workbook.Sheet);
            _filePath = path;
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

    private async void IncreaseDecimalsClicked(object? sender, EventArgs e)
    {
        if (_gridView.GetSelectedCellValue() is not CellValue cellValue)
            return;

        // Not very good, ignores localisation.
        switch (cellValue)
        {
            case CellValue.Number n:
                _gridView.UpdateSelectedCellContent((n.Value * 10).ToString());
                break;

            case CellValue.Decimal n:
                _gridView.UpdateSelectedCellContent((n.Value * 10).ToString());
                break;
        }
    }

    private async void DecreaseDecimalsClicked(object? sender, EventArgs e)
    {
        if (_gridView.GetSelectedCellValue() is not CellValue cellValue)
            return;

        // Not very good, ignores localisation.
        switch (cellValue)
        {
            case CellValue.Number n:
                _gridView.UpdateSelectedCellContent((n.Value / 10).ToString());
                break;

            case CellValue.Decimal n:
                _gridView.UpdateSelectedCellContent((n.Value / 10).ToString());
                break;
        }
    }

    private async void CurrencySelected(object? sender, CurrencySelectedEventArgs e)
    {
        CurrencyType? currencyTypeOrNull = e.CurrencyString switch
        {
            "Default" => CurrencyType.DEFAULT,
            "EUR" => CurrencyType.EUR,
            "USD" => CurrencyType.USD,
            "GBP" => CurrencyType.GBP,
            _ => null,
        };

        Console.WriteLine($"DEBUG: CurrencySelected({e.CurrencyString})");

        if (currencyTypeOrNull is not CurrencyType currencyType)
            return;

        if (_gridView.GetSelectedCellKey() is not CellKey cellKey)
            return;

        if (_spreadsheetProviderService.GetCellStyle(cellKey) is not CellStyle style)
            return;

        _spreadsheetProviderService.SetCellStyle(cellKey, style with
        {
            Currency = currencyType
        });
    }

    private void SaveToFile()
    {
        try
        {
            _fileService.Save(_workbook, _filePath!);
            _statusBar.SetStatusText("Saved");
        }
        catch (Exception)
        {
            _statusBar.SetStatusText("Could not save the file");
        }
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
