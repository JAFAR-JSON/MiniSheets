using Avalonia.Controls;
using Avalonia.Input;
using MiniSheets.Core.Format;
using MiniSheets.Core.Model;
using MiniSheets.IO;
using MiniSheets.Platform;
using MiniSheets.UI;
using MiniSheets.UI.Models;

namespace MiniSheets.State;

// Class to handle ui events like clicking cells, changing content, chaging formula content, applying borders
public class SpreadSheetUiEventHandler : ISpreadsheetEventSubscriber
{
    private readonly GridView _gridView;
    private readonly FormulaBar _formulaBar;
    private readonly ToolBar _toolBar;
    private readonly MenuBar _menuBar;
    private readonly StatusBar _statusBar;
    private readonly WorkbookStore _workbookStore;
    private readonly SettingsService _settingsService;
    private readonly AppSettings _appSettings;
    private readonly LocaleSettings _localeSettings;
    private readonly WorkbookSerializer _workbookSerializer;
    private readonly KeyboardHandler _keyboardHandler;

    private Sheet Sheet => _workbookStore.GetWorkbook().Sheet;
    private bool _closeConfirmed;

    private string? _workbookFilePath = null;
    private string _workbookFilename => _workbookFilePath is null
        ? "Untitled"
        : Path.GetFileName(_workbookFilePath)
        ;
    private bool   _workbookIsDirty = false;

    public SpreadSheetUiEventHandler(WorkbookStore workbookStore, GridView gridView, FormulaBar formulaBar, MenuBar menuBar, ToolBar toolBar, StatusBar statusBar, SettingsService settingsService, LocaleSettings localeSettings, AppSettings appSettings, KeyboardHandler keyboardHandler)
    {
        _gridView = gridView;
        _formulaBar = formulaBar;
        _toolBar = toolBar;
        _menuBar = menuBar;
        _statusBar = statusBar;
        _workbookStore = workbookStore;
        _settingsService = settingsService;
        _appSettings = appSettings;
        _localeSettings = localeSettings;
        _keyboardHandler = keyboardHandler;
        _workbookSerializer = new WorkbookSerializer();

        // Subscribe to events
        _formulaBar.ChangeGridCellContent += UpdateSelectedCellContent;
        _formulaBar.EnterPressed += MoveDownToNextCell;
        _formulaBar.GoToCell += SendGridToCell;
        _formulaBar.StatusTextChanged += ChangeStatusBarText;
        _formulaBar.FocusOnCellGrid += FocusOnCellGrid;
        _formulaBar.EditFinished += FinishFormulaBarEdit;
        // When the selected cell changes, update both formula-bar fields
        _gridView.SelectedCellChanged += UpdateFormulaBar;
        _gridView.StatusTextChanged += ChangeStatusBarText;
        _gridView.CellContentChanged += MarkDirty;
        _gridView.ShowMessageBox += ShowGridViewMessageBox;
        // When the "Borders" menu item is clicked, apply a border to the selected cell in the grid view
        _menuBar.BordersClicked += ApplyBorderToSelectedCell;
        _menuBar.FillClicked += ShowFillPalette;
        _menuBar.TextColourClicked += ShowTextPalette;
        _menuBar.FormatClicked += FormatSelected;
        _menuBar.CurrencyClicked += CurrencySelected;
        _menuBar.IncreaseDecimalsClicked += IncreaseDecimalsClicked;
        _menuBar.DecreaseDecimalsClicked += DecreaseDecimalsClicked;
        _menuBar.UndoButtonClicked += UndoButtonClicked;
        _menuBar.RedoButtonClicked += RedoButtonClicked;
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
        _menuBar.ExitClicked += ExitClicked;

        _toolBar.NewClicked += NewClicked;
        _toolBar.OpenClicked += OpenClicked;
        _toolBar.SaveClicked += SaveClicked;
        _toolBar.CopyButtonClicked += CopySelectedCellContent;
        _toolBar.PasteButtonClicked += PasteIntoSelectedCell;
        _toolBar.CutButtonClicked += CutSelectedCellContent;
        _toolBar.UndoButtonClicked += UndoButtonClicked;
        _toolBar.RedoButtonClicked += RedoButtonClicked;
        _toolBar.IncreaseDecimalsClicked += IncreaseDecimalsClicked;
        _toolBar.DecreaseDecimalsClicked += DecreaseDecimalsClicked;
        _toolBar.CurrencySelected += CurrencySelected;
        _toolBar.FillColourSelected += FillColourSelected;
        _toolBar.TextColourSelected += TextColourSelected;
        _toolBar.FormatSelected += FormatSelected;
    }

    private void FinishFormulaBarEdit(object? sender, EventArgs e)
    {
        _gridView.FinishFormulaBarEdit();
    }

    private void OpenSettingsScreen(object? sender, EventArgs e)
    {
        var settingsScreen = new Settings(_appSettings, _settingsService);
        settingsScreen.ChangeLocaleBarText += SetLocaleText;
        settingsScreen.RefreshVisibleCells += RefreshVisibleCells;
        settingsScreen.Show();
    }

    private void UndoButtonClicked(object? sender, EventArgs e)
    {
        if (_gridView.CancelPendingCut() || !_workbookStore.CanUndo)
            return;
        _workbookStore.Undo();
        MarkDirty(sender, e);
    }

    private void RedoButtonClicked(object? sender, EventArgs e)
    {
        if (_gridView.CancelPendingCut() || !_workbookStore.CanRedo)
            return;
        _workbookStore.Redo();
        MarkDirty(sender, e);
    }

    private void RefreshVisibleCells(object? sender, string text)
    {
        _gridView.RefreshVisibleCells();
    }

    public void Update(SpreadsheetEvent spreadsheetEvent)
    {
        switch (spreadsheetEvent)
        {
            case SpreadsheetEvent.CellsChanged cellsChanged:
                {
                    _gridView.AddDirtyCells(cellsChanged.Cells.ToList());
                    _gridView.RefreshVisibleCells();
                }
                break;

            case SpreadsheetEvent.Sequence sequence:
                foreach (var e in sequence.Events)
                {
                    Update(e);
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

        if (_gridView.GetSelectedCellKey() is CellKey cellKey)
        {
            var style = _workbookStore.GetCellStyle(cellKey);
            _toolBar.ShowFormat(style.Format);
            //_toolBar.ShowCurrency(style.Format == CellFormat.Currency ? style.Currency : null);
        }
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

        var csvText = csvReader.ReadCsv(filePath);
        if (csvReader.ReadError != null)
        {
            string detail = csvReader.ReadException != null
                ? Logger.OsError(csvReader.ReadException)
                : csvReader.ReadError;
            Logger.Log(
                LoggerErrorLevel.ERROR,
                $"Could not read \"{filePath}\" as UTF-8 text. {detail}",
                csvReader.ReadException);
            await ShowMessage(MessageBoxEnum.ImportReadFailed, Path.GetFileName(filePath), csvReader.ReadError);
            return;
        }
        csvReader.ParseCsv(csvText);

        var importCSVScreen = new ImportCSVScreen(csvReader, _gridView);
        importCSVScreen.Show();
    }

    private async void NewClicked(object? sender, EventArgs e)
    {
        if (!await CheckUnsavedChanges())
            return;

        _workbookFilePath = null;
        _workbookIsDirty = false;
        _gridView.LoadWorkbook(new Workbook());
        UpdateMainWindowTitle();
    }

    private async void OpenClicked(object? sender, EventArgs e)
    {
        if (!await CheckUnsavedChanges())
            return;

        var path = await DialogService.PickOpenFile();
        if (path == null)
            return;

        var fileName = Path.GetFileName(path);
        try
        {
            var text = FileService.Load(path); 
            var workbook = _workbookSerializer.Deserialize(text);
            _gridView.LoadWorkbook(workbook);
            _gridView.GoToCell("A", "1");

            _workbookFilePath = path;
            _workbookIsDirty = false;

            UpdateMainWindowTitle();
            _statusBar.SetStatusText("Opened");
            Logger.Log(LoggerErrorLevel.INFO, $"Opened {path}");
        }
        catch (WorkbookFileException exception)
        {
            Logger.Log(LoggerErrorLevel.WARN, $"Rejected {path}: {exception.Message}");
            var message = exception.IsNewerVersion
                ? MessageBoxEnum.NewerVersion
                : MessageBoxEnum.InvalidWorkbook;
            await ShowMessage(message, Path.GetFileName(path));
        }
        catch (Exception exception)
        {
            Logger.Log(LoggerErrorLevel.ERROR, $"Open failed: {path}: {Logger.OsError(exception)}", exception);
            await ShowMessage(MessageBoxEnum.ReadFailed, Path.GetFileName(path), exception.Message);
        }
    }

    private async void SaveClicked(object? sender, EventArgs e)
    {
        if (_workbookFilePath is null)
        {
            SaveAsClicked(sender, e);
            return;
        }

        await SaveToFile(_workbookFilePath);
    }

    private async void SaveAsClicked(object? sender, EventArgs e)
    {
        var path = await DialogService.PickSaveFile(_workbookFilename);
        if (path == null)
            return;

        await SaveToFile(path);
    }

    private async void IncreaseDecimalsClicked(object? sender, EventArgs e)
    {
        if (_gridView.GetSelectedCellKey() is not CellKey cellKey)
            return;

        var style = _workbookStore.GetCellStyle(cellKey);
        _workbookStore.SetCellStyle(cellKey, style with { Decimals = style.Decimals + 1 });
        MarkDirty(sender, e);
    }

    private async void DecreaseDecimalsClicked(object? sender, EventArgs e)
    {
        if (_gridView.GetSelectedCellKey() is not CellKey cellKey)
            return;

        var style = _workbookStore.GetCellStyle(cellKey);
        _workbookStore.SetCellStyle(cellKey, style with { Decimals = style.Decimals - 1 });
        MarkDirty(sender, e);
    }

    private async void CurrencySelected(object? sender, CurrencySelectedEventArgs e)
    {
        if (_gridView.GetSelectedCellKey() is not CellKey cellKey) return;
        var style = _workbookStore.GetCellStyle(cellKey);

        // Console.WriteLine($"DEBUG: CurrencySelected({e.CurrencyString})");
        _gridView.CancelPendingCut();
        var currency = e.CurrencyString.ToCurrency();
        _workbookStore.SetCellStyle(cellKey, style with
        {
            Format = CellFormat.Currency,
            Currency = currency
        });
        _toolBar.ShowFormat(CellFormat.Currency);
        _toolBar.ShowCurrency(currency);
        MarkDirty(sender, e);
    }

    private void FormatSelected(object? sender, CellFormat format)
    {
        if (_gridView.GetSelectedCellKey() is not CellKey cellKey) return;
        var style = _workbookStore.GetCellStyle(cellKey);

        // Selecting a cell also calls this
        if (style.Format == format) return;

        _workbookStore.SetCellStyle(cellKey, style with
        {
            Format = format,
            Decimals = 2,
            Currency = format == CellFormat.Currency
            ? style.Currency ?? _localeSettings.DefaultCurrency
            : null
        });

        _toolBar.ShowFormat(format);
        _toolBar.ShowCurrency(format == CellFormat.Currency
            ? style.Currency ?? _localeSettings.DefaultCurrency
            : null);
        MarkDirty(sender, EventArgs.Empty);
    }

    private void ShowFillPalette(object? sender, EventArgs e)
    {
        _toolBar.ShowFillPalette();
    }

    private void ShowTextPalette(object? sender, EventArgs e)
    {
        _toolBar.ShowTextPalette();
    }

    private void FillColourSelected(object? sender, string? colour)
    {
        if (_gridView.GetSelectedCellKey() is not CellKey cellKey) return;
        if (_workbookStore.GetCellStyle(cellKey) is not CellStyle style) return;

        _workbookStore.SetCellStyle(cellKey, style with { Fill = colour ?? "#FFFFFF" });
        MarkDirty(sender, EventArgs.Empty);
    }

    private void TextColourSelected(object? sender, string? colour)
    {
        if (_gridView.GetSelectedCellKey() is not CellKey cellKey) return;
        if (_workbookStore.GetCellStyle(cellKey) is not CellStyle style) return;

        _workbookStore.SetCellStyle(cellKey, style with { TextColor = colour ?? "#000000" });
        MarkDirty(sender, EventArgs.Empty);
    }

    private void ApplyBorderToSelectedCell(object? sender, EventArgs e)
    {
        if (_gridView.GetSelectedCellKey() is not CellKey cellKey) return;
        if (_workbookStore.GetCellStyle(cellKey) is not CellStyle style) return;

        _workbookStore.SetCellStyle(cellKey, style with { HasBorders = !style.HasBorders });
        MarkDirty(sender, e);
    }

    private async Task SaveToFile(string path)
    {
        try
        {
            var workbook = _workbookStore.GetWorkbook();
            workbook.ModifiedAt = DateTime.UtcNow;
            var text = _workbookSerializer.Serialize(workbook);
            FileService.Save(path, text);

            _workbookFilePath = path;
            _workbookIsDirty  = false;

            UpdateMainWindowTitle();
            _statusBar.SetStatusText("Saved");
            Logger.Log(LoggerErrorLevel.INFO, $"Saved {path}");
        }
        catch (Exception exception)
        {
            Logger.Log(LoggerErrorLevel.ERROR, $"Save failed: {path}: {Logger.OsError(exception)}", exception);
            await ShowMessage(MessageBoxEnum.SaveFailed, Path.GetFileName(path), exception.Message);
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

        if (_closeConfirmed || !_workbookIsDirty)
            return;

        // Closing cant wait for the dialog
        e.Cancel = true;

        if (!await CheckUnsavedChanges())
            return;

        _closeConfirmed = true;
        ExitClicked(sender, e);
    }

    internal void WindowKeyDown(object? sender, KeyEventArgs e)
    {
        var action = _keyboardHandler.GetApplicationAction(e);

        if (action == KeyboardAction.None)
            return;

        // Finish editing the cell first
        _gridView.FinishEditing();
        _gridView.FinishFormulaBarEdit();
        e.Handled = true;

        switch (action)
        {
            case KeyboardAction.NewWorkbook:
                NewClicked(sender, e);
                break;

            case KeyboardAction.OpenWorkbook:
                OpenClicked(sender, e);
                break;

            case KeyboardAction.SaveWorkbook:
                SaveClicked(sender, e);
                break;

            case KeyboardAction.SaveWorkbookAs:
                SaveAsClicked(sender, e);
                break;
        }
    }

    // If the user cancelled it will return false
    private async Task<bool> CheckUnsavedChanges()
    {
        if (!_workbookIsDirty)
            return true;

        if (TopLevel.GetTopLevel(_gridView) is not Window window)
            return true;

        var result = await new MessageBox(MessageBoxEnum.UnsavedChanges, _workbookFilename).ShowDialog<string?>(window);

        if (result == "Save")
        {
            var path = _workbookFilePath;
            if (path == null)
            {
                path = await DialogService.PickSaveFile(_workbookFilename);
                if (path == null)
                    return false;
            }

            await SaveToFile(path);
            return !_workbookIsDirty;
        }

        return result == "Don't save";
    }

    private async void ShowGridViewMessageBox(object? sender, (MessageBoxEnum message, string fileName, string? detail) e)
    {
        await ShowMessage(e.message, e.fileName, e.detail);
    }
    
    private async Task ShowMessage(MessageBoxEnum message, string name, string? detail = null)
    {
        if (TopLevel.GetTopLevel(_gridView) is not Window window)
            return;

        await new MessageBox(message, name, detail).ShowDialog<string?>(window);
    }

    private void MarkDirty(object? sender, EventArgs e)
    {
        _workbookIsDirty = true;
        UpdateMainWindowTitle();
    }

    private void UpdateMainWindowTitle()
    {
        if (TopLevel.GetTopLevel(_gridView) is not Window window)
            return;

        window.Title = "MiniSheets - " + _workbookFilename + (_workbookIsDirty ? "*" : "");
    }
}
