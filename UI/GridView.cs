using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Layout;
using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MiniSheets.Core.Model;
using MiniSheets.State;
using MiniSheets.Shared;
using MiniSheets.IO;
using MiniSheets.UI.Models;
using Avalonia.Controls.Primitives;

namespace MiniSheets.UI;

public class GridView : Border
{
    private readonly Grid _grid;

    private readonly ScrollViewer _scrollViewer;
    private readonly WorkbookStore _workbookStore;

    private readonly Dictionary<CellKey, Border> _visibleCells = new();

    private const double CellWidth = 110;
    private const double CellHeight = 30;
    private const int InitialRows = 20;
    private const int InitialColumns = 20;
    private const int MaxRows = 10000;
    private const int MaxColumns = 702;
    private const int MaxCellLength = 32767;

    private Border? _selectedCell;
    private TextBox? _activeTextBox;
    private Border? _editingCell;
    private string _editingOriginalText = string.Empty;
    private Border? _formulaBarDraftCell;
    private CellKey? _formulaBarDraftCellKey;
    private string? _formulaBarDraftText;
    private bool _isHandlingNavigation;
    private bool _firstRowIsHeader;
    private CellKey? _pendingCutCellKey;

    public event EventHandler<(string cellName, string text)>? SelectedCellChanged;
    public event EventHandler<string>? StatusTextChanged;
    public event EventHandler? CellContentChanged;

    private List<CellKey> _dirtyCells = new();

    private readonly Clipboard _clipboard;
    private readonly GridRenderer _gridRenderer;
    private readonly KeyboardHandler _keyboardHandler;

    public GridView(WorkbookStore workbookStore, KeyboardHandler keyboardHandler)
    {
        _workbookStore = workbookStore;
        _clipboard = new Clipboard(workbookStore);
        _keyboardHandler = keyboardHandler;
        // Clipboard events
        _clipboard.PendingCutChanged += (_, cellKey) =>
        {
            _pendingCutCellKey = _clipboard.PendingCutCellKey;
            RefreshVisibleCells();
        };
        _clipboard.CellPasted += (_, _) =>
        {
            RefreshVisibleCells(GetDirtyCellsDestructive());
            CellContentChanged?.Invoke(this, EventArgs.Empty);
        };
        Padding = new Thickness(10);

        _grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions(
                string.Join(", ",
                    new[] { "45" }.Concat(
                        Enumerable.Repeat(CellWidth.ToString(), InitialColumns)
                    )
                )
            ),
            RowDefinitions = CreateInitialRowDefinitions(),
            ColumnSpacing = 0,
            RowSpacing = 0
        };

        _scrollViewer = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _grid
        };
        Child = _scrollViewer;

        _gridRenderer = new GridRenderer(_grid, _scrollViewer, _visibleCells, _workbookStore);
        _scrollViewer.ScrollChanged += (_, _) => OnScrollChanged();
        AttachedToVisualTree += (_, _) =>
        {
            VirtualizeVisibleCells();
            Dispatcher.UIThread.Post(
                () => _selectedCell?.Focus(),
                DispatcherPriority.Input);
        };

        Initialize();
    }

    private void Initialize()
    {
        _gridRenderer.Initialize();
        _gridRenderer.InitializeCells(CreateInteractiveCell);

        var firstCell = _gridRenderer.GetVisibleCell(new CellKey(0, 1));
        if (firstCell != null)
        {
            CellClicked(firstCell);
        }
    }

    private static RowDefinitions CreateInitialRowDefinitions()
    {
        var rowDefinitions = new RowDefinitions
        {
            new RowDefinition(new GridLength(CellHeight))
        };

        for (var row = 0; row < InitialRows; row++)
            rowDefinitions.Add(new RowDefinition(new GridLength(CellHeight)));

        return rowDefinitions;
    }

    private Border CreateInteractiveCell(CellKey cellKey)
    {
        int rowIndex = cellKey.Row - 1;
        int columnIndex = cellKey.Column + 1;
        bool isPendingCut = _pendingCutCellKey is CellKey pendingKey &&
                            pendingKey.Equals(cellKey);

        var cell = _gridRenderer.CreateCell(
            cellKey,
            cellKey.Row == 1 && _firstRowIsHeader,
            isPendingCut);

        cell.PointerPressed += (_, e) =>
        {
            CellClicked(cell);
            cell.Focus();
            e.Handled = true;
        };

        // On hover
        cell.PointerEntered += async (_, e) =>
        {
            var cellKey = GridRenderer.GetCellKey(cell);
            var cellValue = _workbookStore.GetCellValue(cellKey);

            if (cellValue is CellValue.Error err)
            {
                var tooltipMessage = err switch
                {
                    CellValue.Error.Generic => "The formula cannot be parsed, is too long or too deep, or a function got the wrong number of arguments",
                    CellValue.Error.Name    => "Unknown function name",
                    CellValue.Error.Ref     => "Reference outside A1:ZZ10000, or to a deleted row or column",
                    CellValue.Error.Value   => "Wrong type of operand, or a range where one value is expected",
                    CellValue.Error.DivBy0  => "Division by zero",
                    CellValue.Error.Num     => "Invalid numeric result (overflow, date out of range)",
                    CellValue.Error.Circ    => "The cell is part of a circular reference",
                    _ => "",
                };
                ToolTip.SetTip(cell, tooltipMessage);
                ToolTip.SetShowDelay(cell, 1000);
            }
        };

        // On dehover
        cell.PointerExited += async (_, e) =>
        {
            ToolTip.SetTip(cell, null);
        };

        cell.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Source != cell)
                return;

            var action = _keyboardHandler.GetAction(e, KeyboardContext.Cell);
            e.Handled = HandleCellKeyboardAction(action, cell, rowIndex, columnIndex, e);
        }, RoutingStrategies.Bubble, handledEventsToo: true);

        cell.DoubleTapped += (_, e) =>
        {
            EditMode(cell, rowIndex, columnIndex);
            e.Handled = true;
        };

        return cell;
    }

    private bool HandleCellKeyboardAction(
        KeyboardAction action,
        Border cell,
        int rowIndex,
        int columnIndex,
        KeyEventArgs keyEvent)
    {
        switch (action)
        {
            case KeyboardAction.CancelPendingCut:
                CancelPendingCut();
                break;
            case KeyboardAction.ClearContents:
                ClearCellContents(cell);
                break;
            case KeyboardAction.Undo:
                CancelPendingCut();
                _workbookStore.Undo();
                RefreshVisibleCells();
                break;
            case KeyboardAction.Redo:
                CancelPendingCut();
                _workbookStore.Redo();
                RefreshVisibleCells();
                break;
            case KeyboardAction.Copy:
                _ = _clipboard.CopyCellAsync(GridRenderer.GetCellKey(cell));
                break;
            case KeyboardAction.Paste:
                _ = _clipboard.PasteAsync(GridRenderer.GetCellKey(cell));
                break;
            case KeyboardAction.Cut:
                _ = _clipboard.CutCellAsync(GridRenderer.GetCellKey(cell));
                break;
            case KeyboardAction.Edit:
                EditMode(cell, rowIndex, columnIndex);
                break;
            case KeyboardAction.Navigate:
                return HandleNavigationKey(rowIndex, columnIndex, keyEvent);
            case KeyboardAction.StartInput:
                EnterMode(cell, rowIndex, columnIndex, keyEvent);
                break;
            case KeyboardAction.None:
                return false;
            default:
                return true;
        }

        return true;
    }

    private void ClearCellContents(Border cell)
    {
        var cellKey = GridRenderer.GetCellKey(cell);
        if (_workbookStore.GetRawCellText(cellKey) == string.Empty)
            return;

        CancelPendingCut();
        _workbookStore.SetCellText(cellKey, string.Empty);
        RefreshVisibleCells(new[] { cellKey });
        CellContentChanged?.Invoke(this, EventArgs.Empty);
    }

    private void EnterMode(Border cell, int rowIndex, int columnIndex, KeyEventArgs keyEvent)
    {
        StartEditing(cell, rowIndex, columnIndex, KeyboardContext.EnterMode, keyEvent.KeySymbol);
    }

    private void EditMode(Border cell, int rowIndex, int columnIndex)
    {
        StartEditing(cell, rowIndex, columnIndex, KeyboardContext.EditMode);
    }

    private void StartEditing(
        Border cell,
        int rowIndex,
        int columnIndex,
        KeyboardContext context,
        string? initialInput = null)
    {
        if (_activeTextBox != null)
            return;

        CancelPendingCut();

        var cellKey = GridRenderer.GetCellKey(cell);
        _editingOriginalText = _workbookStore.GetRawCellText(cellKey);

        var textBox = CreateEditor(cellKey, _editingOriginalText + (initialInput ?? string.Empty));
        _gridRenderer.ResetCellBorder(cell);
        cell.Child = textBox;

        _activeTextBox = textBox;
        _editingCell = cell;
        _gridRenderer.EditingCell = cell;

        StatusTextChanged?.Invoke(this, context == KeyboardContext.EnterMode ? "Enter" : "Edit");
        textBox.CaretIndex = textBox.Text?.Length ?? 0;
        textBox.Focus();

        textBox.LostFocus += OnEditorLostFocus;
        textBox.TextChanged += (_, _) => NotifySelectedCellChanged(cell, textBox.Text ?? string.Empty);
        textBox.AddHandler(
            KeyDownEvent,
            (_, e) => HandleEditorKeyDown(e, cell, rowIndex, columnIndex, textBox, context),
            RoutingStrategies.Bubble,
            handledEventsToo: true);

    }

    private TextBox CreateEditor(CellKey cellKey, string text)
    {
        return new TextBox
        {
            Text = text,
            FontSize = 14,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            VerticalContentAlignment = VerticalAlignment.Center,
            Foreground = _gridRenderer.GetCellForeground(cellKey),
            Styles = { _gridRenderer.CreateTextBoxFocusStyle(cellKey) }
        };
    }

    private void HandleEditorKeyDown(
        KeyEventArgs keyEvent,
        Border cell,
        int rowIndex,
        int columnIndex,
        TextBox textBox,
        KeyboardContext context)
    {
        var action = _keyboardHandler.GetAction(keyEvent, context);
        HandleEditingKeyboardAction(action, cell, rowIndex, columnIndex, textBox, keyEvent);
    }

    private void OnEditorLostFocus(object? sender, RoutedEventArgs e)
    {
        FinishEditing();
    }

    private void HandleEditingKeyboardAction(
        KeyboardAction action,
        Border cell,
        int rowIndex,
        int columnIndex,
        TextBox textBox,
        KeyEventArgs keyEvent)
    {
        switch (action)
        {
            case KeyboardAction.Navigate:
                keyEvent.Handled = HandleNavigationKey(rowIndex, columnIndex, keyEvent);
                break;
            case KeyboardAction.CancelEdit:
                textBox.Text = _editingOriginalText;
                FinishEditing();
                CellClicked(cell);
                cell.Focus();
                keyEvent.Handled = true;
                break;
            case KeyboardAction.None:
                break;
        }
    }

    private void OnScrollChanged()
    {
        _gridRenderer.OnScrollChanged();
        VirtualizeVisibleCells();
    }

    private void VirtualizeVisibleCells()
    {
        _gridRenderer.VirtualizeVisibleCells();

        foreach (CellKey cellKey in _gridRenderer.GetMissingVisibleCells())
            _gridRenderer.EnsureCellVisible(cellKey, CreateInteractiveCell);
    }

    public void UpdateSelectedCellContent(string text)
    {
        if (_selectedCell == null)
            return;

        Border selectedCell = _selectedCell;
        CellKey cellKey = GridRenderer.GetCellKey(selectedCell);
        if (IsFormulaBarDraftCell(cellKey))
            ClearFormulaBarDraft();


        UpdateCellContent(cellKey, text, selectedCell);
    }

    private void UpdateCellContent(CellKey cellKey, string text, Border cell)
    {
        string oldText = _workbookStore.GetRawCellText(cellKey);
        if (oldText != text)
        {
            CancelPendingCut();
            _workbookStore.SetCellText(cellKey, text);

            RefreshVisibleCells(GetDirtyCellsDestructive());
            CellContentChanged?.Invoke(this, EventArgs.Empty);
        }

        if (cell.Child is TextBlock || cell.Child is TextBox)
            RefreshVisibleCell(cellKey, cell);

        if (_selectedCell == cell)
            NotifySelectedCellChanged(cell);
    }

    private void RefreshVisibleCells(IEnumerable<CellKey> cellKeys)
    {
        foreach (CellKey cellKey in cellKeys)
        {
            if (_visibleCells.TryGetValue(cellKey, out Border? visibleCell))
                RefreshVisibleCell(cellKey, visibleCell);
        }
    }

    public void RefreshVisibleCells()
        => RefreshVisibleCells(_visibleCells.Keys);

    private void RefreshVisibleCell(CellKey cellKey, Border visibleCell)
    {
        bool isPendingCut = _pendingCutCellKey is CellKey pendingKey && pendingKey.Equals(cellKey);
        string? textOverride = IsFormulaBarDraftCell(cellKey) ? _formulaBarDraftText : null;

        _gridRenderer.RefreshCell(
            cellKey, visibleCell,
            visibleCell == _selectedCell,
            isPendingCut,
            textOverride);

        if (visibleCell.Child is not TextBox && _selectedCell == visibleCell)
            NotifySelectedCellChanged(visibleCell, textOverride);
    }

    public void UpdateRawCellContent(string text)
    {
        if (_selectedCell == null)
            return;

        Border draftCell = _formulaBarDraftCell ?? _selectedCell;
        CellKey draftCellKey = _formulaBarDraftCellKey ?? GridRenderer.GetCellKey(draftCell);
        _formulaBarDraftCell = draftCell;
        _formulaBarDraftCellKey = draftCellKey;

        _formulaBarDraftText = text;
        if (draftCell.Child is TextBlock textBlock)
            textBlock.Text = text;

        if (_selectedCell == draftCell)
            NotifySelectedCellChanged(draftCell, text);
    }

    public void FinishFormulaBarEdit()
    {
        if (_formulaBarDraftCellKey is not CellKey cellKey ||
            _formulaBarDraftCell is not Border draftCell ||
            _formulaBarDraftText is not string draftText)
            return;

        ClearFormulaBarDraft();
        UpdateCellContent(cellKey, draftText, draftCell);
    }

    private void ClearFormulaBarDraft()
    {
        _formulaBarDraftCell = null;
        _formulaBarDraftCellKey = null;
        _formulaBarDraftText = null;
    }

    private bool IsFormulaBarDraftCell(CellKey cellKey)
        => _formulaBarDraftCellKey is CellKey draftCellKey &&
           draftCellKey.Equals(cellKey);

    private bool HandleNavigationKey(int currentRow, int currentColumn, KeyEventArgs keyEvent)
    {
        if (_isHandlingNavigation)
            return true;

        _isHandlingNavigation = true;
        try
        {
            EnterOrArrowPressedOnCell(currentRow, currentColumn, keyEvent);
            return true;
        }
        finally
        {
            _isHandlingNavigation = false;
        }
    }

    private void EnterOrArrowPressedOnCell(int currentRow, int currentColumn, KeyEventArgs keyEvent)
    {
        int visibleRows = Math.Max(1, (int)(_scrollViewer.Viewport.Height / CellHeight));
        if (!_keyboardHandler.TryGetNavigationTarget(
                currentRow, currentColumn, keyEvent, visibleRows,
                out int targetRow, out int targetColumn))
            return;

        FinishEditing();

        var targetCellKey = new CellKey(targetColumn - 1, targetRow + 1);
        var nextCell = _gridRenderer.GetVisibleCell(targetCellKey);
        if (nextCell == null)
        {
            SelectCellAt(targetRow, targetColumn);
            return;
        }

        CellClicked(nextCell);
        nextCell.Focus();
    }

    public void CellClicked()
    {
        CancelPendingCut();
        if (_selectedCell == null)
            return;

        FinishEditing();
        CellClicked(_selectedCell);
    }

    private void CellClicked(Border cellBorder)
    {
        // If another cell is being edited, finish editing
        if (_activeTextBox != null && _editingCell != cellBorder)
        {
            FinishEditing();
        }

        Border? previousCell = _selectedCell;
        _selectedCell = cellBorder;
        _gridRenderer.SelectedCell = cellBorder;

        if (previousCell != null && previousCell != cellBorder)
            UpdateCellBorder(previousCell);

        UpdateCellBorder(cellBorder);
        NotifySelectedCellChanged(cellBorder);
        StatusTextChanged?.Invoke(this, "Ready");
    }

    private void NotifySelectedCellChanged(Border cell, string? textOverride = null)
    {
        var row = Grid.GetRow(cell);
        var column = Grid.GetColumn(cell);

        var cellKey = GridRenderer.GetCellKey(cell);
        var cellName = $"{GetColumnName(column - 1)}{row}";

        var rawText = textOverride ?? _workbookStore.GetRawCellText(cellKey);

        SelectedCellChanged?.Invoke(this, (cellName, rawText));
    }

    public void MoveDownToNextCell()
    {
        if (_selectedCell == null)
            return;

        var currentRow = Grid.GetRow(_selectedCell) - 1;
        var currentColumn = Grid.GetColumn(_selectedCell);

        SelectCellAt(currentRow + 1, currentColumn);
    }

    public void LoadWorkbook(Workbook workbook)
    {
        CancelPendingCut();
        _workbookStore.SetWorkbook(workbook);

        RefreshVisibleCells();

        if (_selectedCell != null)
            NotifySelectedCellChanged(_selectedCell);
    }

    public async Task CopySelectedCellToClipboardAsync()
    {
        if (_selectedCell == null)
            return;

        await _clipboard.CopyCellAsync(GridRenderer.GetCellKey(_selectedCell));
    }

    public async Task PasteIntoSelectedCellAsync()
    {
        if (_selectedCell == null)
            return;

        await _clipboard.PasteAsync(GridRenderer.GetCellKey(_selectedCell));
    }

    public async Task CutSelectedCellAsync()
    {
        if (_selectedCell == null)
            return;

        await _clipboard.CutCellAsync(GridRenderer.GetCellKey(_selectedCell));
    }

    public bool CancelPendingCut()
    {
        return _clipboard.CancelPendingCut();
    }

    private void SelectCellAt(int row, int column)
    {
        if (!IsValidCellPosition(row, column))
            return;

        var cellKey = new CellKey(column - 1, row + 1);

        _gridRenderer.EnsureRenderedThrough(row + 1, column);

        EventHandler? layoutHandler = null;

        layoutHandler = (_, _) =>
        {
            _grid.LayoutUpdated -= layoutHandler;

            _gridRenderer.ScrollToCell(cellKey);

            Dispatcher.UIThread.Post(() =>
            {
                VirtualizeVisibleCells();

                var cell = _gridRenderer.EnsureCellVisible(
                    cellKey,
                    CreateInteractiveCell);

                CellClicked(cell);
                cell.Focus();

            }, DispatcherPriority.Render);
        };

        _grid.LayoutUpdated += layoutHandler;
        _grid.InvalidateMeasure();
    }

    private static bool IsValidCellPosition(int row, int column)
        => row >= 0 && row < MaxRows && column >= 1 && column <= MaxColumns;


    private void UpdateCellBorder(Border cell)
    {
        bool isPendingCut = _pendingCutCellKey is CellKey pendingKey &&
                           pendingKey.Equals(GridRenderer.GetCellKey(cell));
        _gridRenderer.UpdateCellBorder(cell, cell == _selectedCell, isPendingCut);
    }

    public void FinishEditing()
    {
        if (_activeTextBox == null || _editingCell == null)
            return;

        var textBox = _activeTextBox;
        var cell = _editingCell;
        var cellKey = GridRenderer.GetCellKey(cell);

        SaveEditorText(textBox, cellKey, cell);
        ResetEditingState();
        StatusTextChanged?.Invoke(this, "Ready");
    }

    private void SaveEditorText(TextBox textBox, CellKey cellKey, Border cell)
    {
        if (textBox.Text == null)
            return;

        string text = NormalizeCellText(textBox.Text);
        if (text != _editingOriginalText)
        {
            if (IsFormulaBarDraftCell(cellKey))
                ClearFormulaBarDraft();

            UpdateCellContent(cellKey, text, cell);
        }

        var formattedText = _workbookStore.GetFormattedCellText(cellKey);
        cell.Child = _gridRenderer.CreateCellTextBlock(formattedText);
        RefreshVisibleCell(cellKey, cell);
    }

    private static string NormalizeCellText(string text)
    {
        if (text.Length > MaxCellLength)
            text = text[..MaxCellLength];

        return text.Replace('\r', ' ').Replace('\n', ' ');
    }

    private void ResetEditingState()
    {
        _activeTextBox = null;
        _editingCell = null;
        _gridRenderer.EditingCell = null;
        _editingOriginalText = string.Empty;
    }

    public void GoToCell(string columnName, string rowName)
    {
        if (!int.TryParse(rowName, out int row) || row < 1 || row > MaxRows)
            return;

        int column = ColumnNameToIndex(columnName) + 1;
        if (column < 1 || column > MaxColumns)
            return;
        SelectCellAt(row - 1, column);
    }

    public void ImportCsvValues(List<List<string>> csvValues, bool isFirstRowHeader)
    {
        if (csvValues.Count == 0)
            return;

        int requestedColumnCount = csvValues.Max(row => row.Count);
        bool exceedsGridLimits = csvValues.Count > MaxRows || requestedColumnCount > MaxColumns;

        if (exceedsGridLimits)
        {
            StatusTextChanged?.Invoke(this,
                $"CSV exceeds maximum size of {MaxRows} rows or {MaxColumns} columns. Further rows and columns have been dropped.");
        }

        var limitedValues = csvValues
            .Take(MaxRows)
            .Select(row => row.Take(MaxColumns).ToList())
            .ToList();

        var workbook = new CsvSerializer().Deserialize(limitedValues);

        CancelPendingCut();
        _workbookStore.SetWorkbookUndoable(workbook);
        _firstRowIsHeader = isFirstRowHeader;
        UpdateVisibleHeaderFormatting();

        SelectCellAt(0, 1);
        CellContentChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateVisibleHeaderFormatting()
    {
        foreach (var (cellKey, cell) in _visibleCells)
        {
            if (cellKey.Row != 1 || cell.Child is not TextBlock textBlock)
                continue;

            textBlock.FontWeight = _firstRowIsHeader
                ? FontWeight.Bold
                : FontWeight.Normal;
        }
    }

    public CellKey? GetSelectedCellKey()
        => _selectedCell switch
        {
            Border border => GridRenderer.GetCellKey(border),
            _ => null
        };

    private string GetColumnName(int index)
        => ColumnEncodingConverter.Encode(index) ?? "";

    private int ColumnNameToIndex(string columnName)
        => ColumnEncodingConverter.Decode(columnName) ?? 0;

    public List<CellKey> GetDirtyCellsDestructive()
    {
        var dirtyCells = _dirtyCells;
        _dirtyCells = new();
        return dirtyCells;
    }

    public void AddDirtyCells(List<CellKey> dirtyCells)
    {
        _dirtyCells.AddRange(dirtyCells);
    }
}
