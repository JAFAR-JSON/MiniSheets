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

       

        _toolBar.CopyButtonClicked += CopySelectedCellContent;
        _toolBar.PasteButtonClicked += PasteIntoSelectedCell;
        _toolBar.CutButtonClicked += CutSelectedCellContent;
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
}
