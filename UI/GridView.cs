using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Layout;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Styling;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MiniSheets.Core.Model;
using MiniSheets.State;
using MiniSheets.Shared;
using MiniSheets.IO;
using Avalonia.Collections;
using Avalonia.Controls.Shapes;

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
    private const int ScrollBuffer = 5;

    private const int MaxRows = 10000;
    private const int MaxColumns = 702;
    private const int MaxCellLength = 32767;

    private int _renderedRows = InitialRows;
    private int _renderedColumns = InitialColumns;
    private bool _isUpdatingScroll;
    private double _lastOffsetX;
    private double _lastOffsetY;
    private const int BatchSize = 20;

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

    private readonly List<Border> _highlightedCells = new();

    public event EventHandler<(string cellName, string text)>? SelectedCellChanged;
    public event EventHandler<string>? StatusTextChanged;
    public event EventHandler? CellContentChanged;

    private List<CellKey> _dirtyCells = new();

    private readonly Clipboard _clipboard = new();

    public GridView(WorkbookStore workbookStore)
    {
        _workbookStore = workbookStore;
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
        CreateHeaders();
        CreateInitialRows();

        var firstCell = GetCell(0, 1);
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

    // Add a cell to the grid if it is not already visible
    private void AddVisibleCell(int row, int column)
    {
        var key = new CellKey(column - 1, row);

        if (_visibleCells.ContainsKey(key))
            return;

        var cell = CreateDynamicCell(row, column);

        _grid.Children.Add(cell);
        _visibleCells.Add(key, cell);
    }

    // Remove a cell from the grid if it not visible anymore
    private void RemoveVisibleCell(CellKey key)
    {
        if (!_visibleCells.TryGetValue(key, out var cell))
            return;

        if (cell == _selectedCell || cell == _editingCell)
            return;

        _grid.Children.Remove(cell);
        _visibleCells.Remove(key);
    }

    private void AddRows(int count)
    {
        for (int i = 0; i < count; i++)
        {
            int rowIndex = _renderedRows;

            _grid.RowDefinitions.Add(
                new RowDefinition(new GridLength(CellHeight))
            );

            _renderedRows++;
        }
    }

    private void AddColumns(int count)
    {
        for (int i = 0; i < count; i++)
        {    
            int columnIndex = _renderedColumns + 1;

            _grid.ColumnDefinitions.Add(
                new ColumnDefinition(new GridLength(CellWidth))
            );

            CreateColumnHeader(columnIndex);

            _renderedColumns++;
        }
    }

    // Removes columns that are not longer visible completely
    private void RemoveColumnsTo(int columnCount)
    {
        columnCount = Math.Max(InitialColumns, columnCount);
        if (columnCount >= _renderedColumns)
            return;

        if (_editingCell != null && Grid.GetColumn(_editingCell) > columnCount)
            FinishEditing();

        foreach (var key in _visibleCells.Keys
                     .Where(key => key.Column >= columnCount)
                     .ToList())
        {
            RemoveVisibleCell(key);
        }

        while (_grid.ColumnDefinitions.Count > columnCount + 1)
            _grid.ColumnDefinitions.RemoveAt(_grid.ColumnDefinitions.Count - 1);

        _renderedColumns = columnCount;
    }

    private void RemoveDownwardRows(int rowCount)
    {
        rowCount = Math.Max(InitialRows, rowCount);
        if (rowCount >= _renderedRows)
            return;

        if (_editingCell != null && Grid.GetRow(_editingCell) > rowCount)
            FinishEditing();

        foreach (var key in _visibleCells.Keys
                     .Where(key => key.Row >= rowCount)
                     .ToList())
        {
            RemoveVisibleCell(key);
        }

        while (_grid.RowDefinitions.Count > rowCount + 1)
            _grid.RowDefinitions.RemoveAt(_grid.RowDefinitions.Count - 1);

        _renderedRows = rowCount;
    }

    private void CreateColumnHeader(int columnIndex)
    {
        var headerText = new TextBlock
        {
            Text = GetColumnName(columnIndex - 1),
            FontSize = 14,
            Foreground = new SolidColorBrush(Color.Parse("#374151")),
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var header = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#f3f4f6")),
            BorderBrush = new SolidColorBrush(Color.Parse("#83878da8")),
            BorderThickness = new Thickness(0.6),
            Child = headerText
        };

        Grid.SetRow(header, 0);
        Grid.SetColumn(header, columnIndex);
        _grid.Children.Add(header);
    }

    private Border CreateDynamicCell(int rowIndex, int columnIndex)
    {
        var cell = new Border
        {
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.Parse("#83878da8")),
            BorderThickness = new Thickness(0.6),
            Child = new TextBlock
            {
                Text = _workbookStore.GetFormattedCellText(
                    new CellKey(columnIndex - 1, rowIndex)),
                FontSize = 14,
                FontWeight = rowIndex == 0 && _firstRowIsHeader
                    ? FontWeight.Bold
                    : FontWeight.Normal,
                Foreground = new SolidColorBrush(Color.Parse("#374151")),
                Padding = new Thickness(4, 0, 0, 0),
                TextAlignment = TextAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left
            },
            Focusable = true
        };

        if (_pendingCutCellKey is CellKey pendingCutCellKey &&
            pendingCutCellKey.Equals(new CellKey(columnIndex - 1, rowIndex)))
        {
            ApplyCutCellBorder(cell);
        }

        cell.PointerPressed += (_, e) =>
        {
            CellClicked(cell);
            cell.Focus();
            e.Handled = true;
        };

        cell.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Source == cell && HandleUndoRedoCommand(e))
            {
                e.Handled = true;
            }
            else if (e.Source == cell && e.Key == Key.Escape)
            {
                CancelPendingCut();
                e.Handled = true;
            }
            else if (e.Source == cell && IsClearContentsKey(e))
            {
                var cellKey = GetCellKey(cell);
                if (_workbookStore.GetRawCellText(cellKey) != "")
                {
                    CancelPendingCut();
                    _workbookStore.SetCellText(cellKey, "");
                    RefreshVisibleCell(cellKey, cell);
                    CellContentChanged?.Invoke(this, EventArgs.Empty);
                }
                e.Handled = true;
            }
            else if (e.Source == cell && IsNavigationKey(e.Key))
            {
                e.Handled = HandleNavigationKey(rowIndex, columnIndex, e);
            }
            else if (e.Source == cell && e.Key == Key.F2)
            {
                EditMode(cell, rowIndex, columnIndex);
                e.Handled = true;
            }
            else if (e.Source == cell && HandleCellClipboardCommand(cell, e))
            {
                e.Handled = true;
            }
            else if (e.Source == cell && IsInputKey(e))
            {
                EnterMode(cell, rowIndex, columnIndex, e);
                e.Handled = true;
            }
        }, RoutingStrategies.Bubble, handledEventsToo: true);

        cell.DoubleTapped += (_, e) =>
        {
            EditMode(cell, rowIndex, columnIndex);
            e.Handled = true;
        };

        Grid.SetRow(cell, rowIndex + 1);
        Grid.SetColumn(cell, columnIndex);

        return cell;
    }

    private void EnterMode(Border cell, int rowIndex, int columnIndex, KeyEventArgs keyEvent)
    {
        if (_activeTextBox != null)
            return;

        CancelPendingCut();
        var cellKey = GetCellKey(cell);
        _editingOriginalText = _workbookStore.GetRawCellText(cellKey);

        var textBox = new TextBox
        {
            Text = _editingOriginalText + keyEvent.KeySymbol,
            FontSize = 14,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            VerticalContentAlignment = VerticalAlignment.Center,
            Styles = { CreateTextBoxFocusStyle() }
        };

        ResetCellBorder(cell);
        cell.Child = textBox;
        _activeTextBox = textBox;
        _editingCell = cell;
        textBox.Focus();
        cell.DoubleTapped += (_, e) =>
        {
            EditMode(cell, rowIndex, columnIndex);
            e.Handled = true;
        };
        StatusTextChanged?.Invoke(this, "Enter");
        textBox.CaretIndex = textBox.Text?.Length ?? 0;
        textBox.LostFocus += (_, _) => FinishEditing();
        textBox.TextChanged += (_, _) =>
        {
            NotifySelectedCellChanged(cell, textBox.Text ?? string.Empty);
        };
        textBox.AddHandler(KeyDownEvent, (_, keyEvent) =>
        {
            if (IsNavigationKey(keyEvent.Key))
            {
                keyEvent.Handled = HandleNavigationKey(rowIndex, columnIndex, keyEvent);
            }
            else if (keyEvent.Key == Key.Escape)
            {
                textBox.Text = _editingOriginalText;
                FinishEditing();
                CellClicked(cell);
                cell.Focus();
                keyEvent.Handled = true;
            }
        }, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private void EditMode(Border cell, int rowIndex, int columnIndex)
    {
        if (_activeTextBox != null)
            return;

        CancelPendingCut();
        var cellKey = GetCellKey(cell);
        _editingOriginalText = _workbookStore.GetRawCellText(cellKey);

        var textBox = new TextBox
        {
            Text = _editingOriginalText,
            FontSize = 14,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            VerticalContentAlignment = VerticalAlignment.Center,
            Styles = { CreateTextBoxFocusStyle() }
        };

        ResetCellBorder(cell);
        cell.Child = textBox;
        _activeTextBox = textBox;
        _editingCell = cell;
        textBox.Focus();
        StatusTextChanged?.Invoke(this, "Edit");
        textBox.CaretIndex = textBox.Text?.Length ?? 0;
        textBox.LostFocus += (_, _) => FinishEditing();
        textBox.TextChanged += (_, _) =>
        {
            NotifySelectedCellChanged(cell, textBox.Text ?? string.Empty);
        };
        textBox.AddHandler(KeyDownEvent, (_, keyEvent) =>
        {
            if (keyEvent.Key is Key.Up or Key.Down)
            {
                keyEvent.Handled = true;
            }
            else if (keyEvent.Key is Key.Enter or Key.Tab)
            {
                keyEvent.Handled = HandleNavigationKey(rowIndex, columnIndex, keyEvent);
            }
            else if (keyEvent.Key == Key.Escape)
            {
                textBox.Text = _editingOriginalText;
                FinishEditing();
                CellClicked(cell);
                cell.Focus();
                keyEvent.Handled = true;
            }
        }, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private void OnScrollChanged()
    {
        if (_isUpdatingScroll)
            return;

        if (_scrollViewer.Viewport.Height <= 0 || _scrollViewer.Viewport.Width <= 0)
        {
            return;
        }

        var requiredRows = (int)Math.Ceiling(
            (_scrollViewer.Offset.Y + _scrollViewer.Viewport.Height) / CellHeight)
            + ScrollBuffer;

        var requiredColumns = (int)Math.Ceiling(
            (_scrollViewer.Offset.X + _scrollViewer.Viewport.Width - 40) / CellWidth)
            + ScrollBuffer;

        if (requiredRows > MaxRows)
            requiredRows = MaxRows;

        if (requiredColumns > MaxColumns)
            requiredColumns = MaxColumns;

        _isUpdatingScroll = true;
        try
        {
            while (_renderedRows < requiredRows)
                AddRows(Math.Min(BatchSize, requiredRows - _renderedRows));

            while (_renderedColumns < requiredColumns)
                AddColumns(Math.Min(BatchSize, requiredColumns - _renderedColumns));

            if (_scrollViewer.Offset.X < _lastOffsetX)
            {
                RemoveColumnsTo(requiredColumns);
            }

            if (_scrollViewer.Offset.Y < _lastOffsetY)
                RemoveDownwardRows(requiredRows);
        }
        finally
        {
            _isUpdatingScroll = false;
        }

        VirtualizeVisibleCells();
        _lastOffsetX = _scrollViewer.Offset.X;
        _lastOffsetY = _scrollViewer.Offset.Y;
    }

    // Remove or create cells when they become visible
    private void VirtualizeVisibleCells()
    {
        var firstRow = Math.Max(0,
            (int)Math.Floor(_scrollViewer.Offset.Y / CellHeight) - ScrollBuffer);
        var lastRow = Math.Min(_renderedRows,
            (int)Math.Ceiling((_scrollViewer.Offset.Y + _scrollViewer.Viewport.Height) / CellHeight)
            + ScrollBuffer);
        var firstColumn = Math.Max(1,
            (int)Math.Floor((_scrollViewer.Offset.X - 40) / CellWidth) - ScrollBuffer + 1);
        var lastColumn = Math.Min(_renderedColumns,
            (int)Math.Ceiling((_scrollViewer.Offset.X + _scrollViewer.Viewport.Width - 40) / CellWidth)
            + ScrollBuffer);

        // Remove offscreen cells while retaining their data in the sheet.
        foreach (var cell in _grid.Children.OfType<Border>().ToList())
        {
            var row = Grid.GetRow(cell) - 1;
            var column = Grid.GetColumn(cell);
            if (row >= 0 && column > 0 &&
                (row < firstRow || row >= lastRow || column < firstColumn || column > lastColumn) &&
                cell != _selectedCell && cell != _editingCell)
            {
                RemoveVisibleCell(new CellKey(column - 1, row));
            }
            // Remove offscreen row headers
            else if (row >= 0 && column == 0 &&
                     (row < firstRow || row >= lastRow))
            {
                _grid.Children.Remove(cell);
            }
        }

        for (var row = firstRow; row < lastRow; row++)
        {
            // Create row headers for visible rows
            if (!_grid.Children.OfType<Border>().Any(cell =>
                    Grid.GetRow(cell) == row + 1 && Grid.GetColumn(cell) == 0))
            {
                CreateRow(row);
            }

            for (var column = firstColumn; column <= lastColumn; column++)
            {
                AddVisibleCell(row, column);
            }
        }
    }

    private void EnsureRenderedThrough(int row, int column)
    {
        _isUpdatingScroll = true;

        try
        {
            if (_renderedRows <= row)
                AddRows(row + 1 - _renderedRows);

            if (_renderedColumns < column)
                AddColumns(column - _renderedColumns);
        }
        finally
        {
            _isUpdatingScroll = false;
        }
    }


    private void CreateHeaders()
    {
        for (int i = -1; i < _renderedColumns; i++)
        {
            var textBlock = new TextBlock
            {
                Text = GetColumnName(i),
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.Parse("#374151")),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var cell = new Border
            {
                Background = new SolidColorBrush(Color.Parse("#f3f4f6")),
                BorderBrush = new SolidColorBrush(Color.Parse("#83878da8")),
                BorderThickness = new Thickness(0.6),
                Child = textBlock
            };

            Grid.SetRow(cell, 0);
            Grid.SetColumn(cell, i + 1);

            _grid.Children.Add(cell);
        }
    }

    private void CreateRow(int rowIndex)
    {
        var textBlock = new TextBlock
        {
            Text = (rowIndex + 1).ToString(),
            FontSize = 14,
            Foreground = new SolidColorBrush(Color.Parse("#374151")),
            Padding = new Thickness(4, 0, 0, 0),
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var numberedCell = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#f3f4f6")),
            BorderBrush = new SolidColorBrush(Color.Parse("#83878da8")),
            BorderThickness = new Thickness(0.6),
            Child = textBlock,

        };

        Grid.SetRow(numberedCell, rowIndex + 1);
        Grid.SetColumn(numberedCell, 0);

        _grid.Children.Add(numberedCell);
        if (rowIndex < InitialRows)
        {
            for (int cellIndex = 1; cellIndex <= _renderedColumns; cellIndex++)
            {
                AddVisibleCell(rowIndex, cellIndex);
            }
        }

    }

    private void CreateInitialRows()
    {
        for (int rowIndex = 0; rowIndex < InitialRows; rowIndex++)
        {
            var textBlock = new TextBlock
            {
                Text = (rowIndex + 1).ToString(),
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.Parse("#374151")),
                Padding = new Thickness(4, 0, 0, 0),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var numberedCell = new Border
            {
                Background = new SolidColorBrush(Color.Parse("#f3f4f6")),
                BorderBrush = new SolidColorBrush(Color.Parse("#83878da8")),
                BorderThickness = new Thickness(0.6),
                Child = textBlock,

            };

            Grid.SetRow(numberedCell, rowIndex + 1);
            Grid.SetColumn(numberedCell, 0);

            _grid.Children.Add(numberedCell);

            for (int cellIndex = 1; cellIndex <= InitialColumns; cellIndex++)
            {
                AddVisibleCell(rowIndex, cellIndex);
            }
        }
    }

    public void UpdateSelectedCellContent(string text, CellStyle? style = null)
    {
        if (_selectedCell == null)
            return;

        Border selectedCell = _selectedCell;
        CellKey cellKey = GetCellKey(selectedCell);
        if (IsFormulaBarDraftCell(cellKey))
            ClearFormulaBarDraft();


        UpdateCellContent(cellKey, text, selectedCell, style);
    }

    private void UpdateCellContent(CellKey cellKey, string text, Border cell, CellStyle? style = null)
    {
        string oldText = _workbookStore.GetRawCellText(cellKey);
        if (oldText != text)
        {
            CancelPendingCut();
            _workbookStore.SetCellText(cellKey, text);

            List<CellKey> recalculatedCells = GetDirtyCellsDestructive();
            RefreshVisibleCells(recalculatedCells);
            CellContentChanged?.Invoke(this, EventArgs.Empty);
        }

        if (style != null)
        {
            CancelPendingCut();
            // TODO: properly apply styles
            _workbookStore.SetCellStyle(cellKey, style);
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
        if (visibleCell.Child is TextBox textBox)
        {
            textBox.Text = _workbookStore.GetRawCellText(cellKey);
            SetCellForeground(cellKey, textBox);
            return;
        }

        if (visibleCell.Child is TextBlock textBlock)
        {
            if (IsFormulaBarDraftCell(cellKey) &&
                _formulaBarDraftText is string draftText)
            {
                textBlock.Text = draftText;
            }
            else
            {
                textBlock.Text = _workbookStore.GetFormattedCellText(cellKey);
            }

            SetCellForeground(cellKey, textBlock);
            if (_selectedCell == visibleCell)
                NotifySelectedCellChanged(
                    visibleCell,
                    IsFormulaBarDraftCell(cellKey) ? _formulaBarDraftText : null);
        }
    }

    private void SetCellForeground(CellKey cellKey, Control control)
    {
        string foregroundColor =
            _workbookStore.GetCellValue(cellKey) is CellValue.Error
                ? "#B00020"
                : "#374151";
        var foreground = new SolidColorBrush(Color.Parse(foregroundColor));

        switch (control)
        {
            case TextBlock textBlock:
                textBlock.Foreground = foreground;
                break;
            case TextBox textBox:
                textBox.Foreground = foreground;
                break;
        }
    }

    public void UpdateRawCellContent(string text)
    {
        if (_selectedCell == null)
            return;

        Border draftCell = _formulaBarDraftCell ?? _selectedCell;
        CellKey draftCellKey = _formulaBarDraftCellKey ?? GetCellKey(draftCell);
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

    private static bool IsClearContentsKey(KeyEventArgs keyEvent)
    {
        if (keyEvent.Key is not (Key.Delete or Key.Back))
            return false;

        return (keyEvent.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) == 0;
    }
    
    private static bool IsNavigationKey(Key key)
    {
        return key is Key.Enter or Key.Left or Key.Right or Key.Up or Key.Down or Key.Tab;
    }

    private static bool IsModifierPressed(KeyEventArgs keyEvent)
    {
        return (keyEvent.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
    }

    private bool HandleUndoRedoCommand(KeyEventArgs keyEvent)
    {
        if (!IsModifierPressed(keyEvent))
            return false;

        switch (keyEvent.Key)
        {
            case Key.Z:
                if (CancelPendingCut())
                    return true;
                _workbookStore.Undo();
                RefreshVisibleCells();
                return true;
            case Key.Y:
                if (CancelPendingCut())
                    return true;
                _workbookStore.Redo();
                RefreshVisibleCells();
                return true;
            default:
                return false;
        }
    }

    private bool HandleCellClipboardCommand(Border cell, KeyEventArgs keyEvent)
    {
        if (!IsModifierPressed(keyEvent))
            return false;

        switch (keyEvent.Key)
        {
            case Key.C:
                _ = CopySelectedCellToClipboardAsync();
                return true;
            case Key.V:
                _ = PasteIntoSelectedCellAsync();
                return true;
            case Key.X:
                _ = CutSelectedCellAsync();
                return true;
            default:
                return false;
        }
    }

    private static string GetFormattedCellText(Border cell)
    {
        return (cell.Child as TextBlock)?.Text
               ?? (cell.Child as TextBox)?.Text
               ?? string.Empty;
    }

    private static CellKey GetCellKey(Border cell)
    {
        return new CellKey(
            Grid.GetColumn(cell) - 1,
            Grid.GetRow(cell) - 1
        );
    }

    private bool HandleNavigationKey(int currentRow, int currentColumn, KeyEventArgs keyEvent)
    {
        if (_isHandlingNavigation)
            return true;

        _isHandlingNavigation = true;
        try
        {
            EnterOrArrowPressedOnCell(
                currentRow,
                currentColumn,
                keyEvent.Key,
                (keyEvent.KeyModifiers & KeyModifiers.Shift) != 0);
            return true;
        }
        finally
        {
            _isHandlingNavigation = false;
        }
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

        // Deselect previous cell
        if (_selectedCell != null && _selectedCell != cellBorder)
        {
            if (_pendingCutCellKey is CellKey previousPendingCutCellKey &&
                previousPendingCutCellKey.Equals(GetCellKey(_selectedCell)))
            {
                ApplyCutCellBorder(_selectedCell);
            }
            else if (!_highlightedCells.Contains(_selectedCell))
            {
                ResetCellBorder(_selectedCell);
                _highlightedCells.Remove(_selectedCell);
            }
            else
            {
                PermenantlyHighlightCell(_selectedCell);
            }
        }

        // Select current cell
        _selectedCell = cellBorder;

        if (_pendingCutCellKey is CellKey selectedPendingCutCellKey &&
            selectedPendingCutCellKey.Equals(GetCellKey(cellBorder)))
        {
            ApplyCutCellBorder(cellBorder);
        }
        else
        {
            cellBorder.BorderBrush = new SolidColorBrush(Color.Parse("#252627"));
            cellBorder.BorderThickness = new Thickness(2);
        }
        NotifySelectedCellChanged(cellBorder);
        StatusTextChanged?.Invoke(this, "Ready");
    }

    private void NotifySelectedCellChanged(Border cell, string? textOverride = null)
    {
        var row = Grid.GetRow(cell);
        var column = Grid.GetColumn(cell);

        var cellKey = GetCellKey(cell);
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

        EnterOrArrowPressedOnCell(currentRow, currentColumn, Key.Enter, false);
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

        CancelPendingCut();
        CellKey source = GetCellKey(_selectedCell);
        string rawInput = _workbookStore.GetRawCellText(source);
        CellStyle? style = _workbookStore.GetCellStyle(source);

        await _clipboard.CopyAsync(rawInput, style, source, ClipboardOperation.Copy);
    }

    public async Task PasteIntoSelectedCellAsync()
    {
        if (_selectedCell == null)
            return;

        ClipboardResults clipboardContent = await _clipboard.PasteAsync();
        if (clipboardContent.RawInput.Length == 0)
            return;

        CellKey targetCell = GetCellKey(_selectedCell);
        if (!clipboardContent.IsInternal)
        {
            string pastedInput = clipboardContent.RawInput.Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
            if (pastedInput.Length == 0)
                return;
            CancelPendingCut();
            UpdateSelectedCellContent(pastedInput);
            return;
        }

        if (clipboardContent.Operation == ClipboardOperation.Cut &&
            clipboardContent.SourceCell is CellKey sourceCell)
        {
            if (sourceCell.Equals(targetCell))
            {
                ClearPendingCut();
                return;
            }

            _workbookStore.MoveCellContents(sourceCell, targetCell, clipboardContent.RawInput,clipboardContent.Style);

            await _clipboard.ClearAsync();
            ClearPendingCut();
            RefreshVisibleCells(GetDirtyCellsDestructive());
            CellContentChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        CancelPendingCut();
        _workbookStore.PasteCellContents(targetCell, clipboardContent.RawInput, clipboardContent.SourceCell, clipboardContent.Style);
        RefreshVisibleCells(GetDirtyCellsDestructive());
        CellContentChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task CutSelectedCellAsync()
    {
        if (_selectedCell == null)
            return;

        CancelPendingCut();
        CellKey source = GetCellKey(_selectedCell);
        var rawInput = _workbookStore.GetRawCellText(source);
        if (rawInput.Length == 0)
            return;

        CellStyle? style = _workbookStore.GetCellStyle(source);
        if (await _clipboard.CopyAsync(rawInput, style, source, ClipboardOperation.Cut))
        {
            _pendingCutCellKey = source;
            ApplyCutCellBorder(_selectedCell);
        }
    }

    public bool CancelPendingCut()
    {
        bool hadPendingCut = _pendingCutCellKey.HasValue;
        ClearPendingCut();
        return hadPendingCut;
    }

    private void ClearPendingCut()
    {
        if (_pendingCutCellKey is not CellKey pendingCutCellKey)
            return;

        _pendingCutCellKey = null;
        _clipboard.ClearInternal();
        if (_visibleCells.TryGetValue(pendingCutCellKey, out Border? cell))
        {
            RemoveCutCellBorder(cell);

            if (cell == _selectedCell)
            {
                cell.BorderBrush = new SolidColorBrush(Color.Parse("#252627"));
                cell.BorderThickness = new Thickness(2);
            }
            else if (_highlightedCells.Contains(cell))
            {
                PermenantlyHighlightCell(cell);
            }
            else
            {
                ResetCellBorder(cell);
            }
        }
    }

    private static void ApplyCutCellBorder(Border cell)
    {
        ResetCellBorder(cell);
        if (cell.Child is Grid existingGrid &&
            existingGrid.Children.OfType<Rectangle>().Any())
        {
            return;
        }

        var content = cell.Child;

        var overlay = new Rectangle
        {
            Stroke = new SolidColorBrush(Color.Parse("#36aa40")),
            StrokeThickness = 2,
            StrokeDashArray = new AvaloniaList<double> { 4, 2 },
            IsHitTestVisible = false
        };

        var grid = new Grid();
        if (content != null)
        {
            cell.Child = null;
            grid.Children.Add(content);
        }

        grid.Children.Add(overlay);
        cell.Child = grid;
    }

    private static void RemoveCutCellBorder(Border cell)
    {
        if (cell.Child is not Grid grid ||
            !grid.Children.OfType<Rectangle>().Any())
        {
            return;
        }

        Control? content = grid.Children.FirstOrDefault(child => child is not Rectangle);
        if (content != null)
            grid.Children.Remove(content);

        cell.Child = content;
    }

    private void EnterOrArrowPressedOnCell(
        int currentRow,
        int currentColumn,
        Key key,
        bool shiftPressed)
    {
        var targetRow = currentRow;
        var targetColumn = currentColumn;

        switch (key)
        {
            case Key.Tab:
                if (!shiftPressed && currentColumn < _renderedColumns)
                {
                    targetColumn++;
                }
                else if (shiftPressed && currentColumn > 1)
                {
                    targetColumn--;
                }
                else if (!shiftPressed)
                {
                    targetColumn = 1;
                    targetRow++;
                }
                else
                {
                    targetColumn = _renderedColumns;
                    targetRow--;
                }
                break;
            case Key.Left when currentColumn > 1:
                targetColumn--;
                break;
            case Key.Right when currentColumn < _renderedColumns:
                targetColumn++;
                break;
            case Key.Up when currentRow > 0:
                targetRow--;
                break;
            case Key.Down when currentRow < _renderedRows - 1:
                targetRow++;
                break;
            case Key.Enter when !shiftPressed && currentRow < _renderedRows - 1:
                targetRow++;
                break;
            case Key.Enter when shiftPressed && currentRow > 0:
                targetRow--;
                break;
            default:
                return;
        }

        FinishEditing();

        var nextCell = GetCell(targetRow, targetColumn);

        if (nextCell != null)
        {
            CellClicked(nextCell);
            nextCell.Focus();
        }
    }

    private void SelectCellAt(int row, int column)
    {
        if (row < 0 || row >= MaxRows || column < 1 || column > MaxColumns)
            return;

        EnsureRenderedThrough(row, column);

        var targetOffsetX = Math.Max(0, (column - 1) * CellWidth - 40);
        var targetOffsetY = Math.Max(0, row * CellHeight);

        Dispatcher.UIThread.Post(() =>
        {
            _scrollViewer.Offset = new Vector(targetOffsetX, targetOffsetY);

            Dispatcher.UIThread.Post(() =>
            {
                VirtualizeVisibleCells();

                var cell = GetCell(row, column);

                if (cell == null)
                {
                    CreateRow(row);
                    AddVisibleCell(row, column);
                    cell = GetCell(row, column);
                }

                if (cell == null)
                    return;

                CellClicked(cell);
                cell.Focus();

            }, DispatcherPriority.Render);
        }, DispatcherPriority.Render);
    }

    private Border? GetCell(int row, int column)
    {
        return _grid.Children
            .OfType<Border>()
            .FirstOrDefault(cell =>
                Grid.GetRow(cell) == row + 1 &&
                Grid.GetColumn(cell) == column);
    }

    public void ApplyBorderToSelectedCell()
    {
        if (_selectedCell == null)
            return;

        if (!_highlightedCells.Contains(_selectedCell))
        {
            // I'm not sure how to make this fit in with the refactor of MiniSheets.Core.Model;
            // _sheet.GetCell
            //     (new CellKey(Grid.GetColumn(_selectedCell) - 1, Grid.GetRow(_selectedCell) - 1))
            //     .IsStyled = true;

            // Right now make hasBorders true, will have to figure out what to do with the multiple style types
            // _sheet.GetCell(new CellKey(Grid.GetColumn(_selectedCell) - 1, Grid.GetRow(_selectedCell) - 1)).StyleId.HasBorders = true;

            _highlightedCells.Add(_selectedCell);
            _selectedCell.Focus();
        }
        else
        {
            // _sheet.GetCell(new CellKey(Grid.GetColumn(_selectedCell) - 1, Grid.GetRow(_selectedCell) - 1)).StyleId.HasBorders = false;

            _highlightedCells.Remove(_selectedCell);
            _selectedCell.BorderBrush = new SolidColorBrush(Color.Parse("#252627"));
            _selectedCell.BorderThickness = new Thickness(2);
            _selectedCell.Focus();
        }
    }

    private static void PermenantlyHighlightCell(Border cell)
    {
        cell.BorderBrush = new SolidColorBrush(Color.Parse("#565b5f"));
        cell.BorderThickness = new Thickness(2);
    }

    private static void ResetCellBorder(Border cell)
    {
        cell.BorderBrush = new SolidColorBrush(Color.Parse("#83878da8"));
        cell.BorderThickness = new Thickness(0.6);
    }

    public void FinishEditing()
    {
        if (_activeTextBox == null || _editingCell == null)
            return;

        var textBox = _activeTextBox;
        var editingCell = _editingCell;

        if (editingCell.Child is TextBox && textBox.Text != null)
        {
            var cellKey = GetCellKey(editingCell);
            if (textBox.Text.Length > MaxCellLength)
            {
                textBox.Text = textBox.Text.Substring(0, MaxCellLength);
            }
            textBox.Text = textBox.Text.Replace("\r", " ").Replace("\n", " ");
            if (textBox.Text != _editingOriginalText)
                UpdateSelectedCellContent(textBox.Text);

            string formattedText =
            _workbookStore.GetFormattedCellText(cellKey);

            var cellContent = new TextBlock
            {
                Text = formattedText,
                FontSize = 14,
                TextAlignment = TextAlignment.Left,
                Padding = new Thickness(4, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            editingCell.Child = cellContent;
            RefreshVisibleCell(cellKey, editingCell);
        }
        StatusTextChanged?.Invoke(this, "Ready");

        _activeTextBox = null;
        _editingCell = null;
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
        int rowCount = Math.Min(csvValues.Count, MaxRows);
        int columnCount = Math.Min(requestedColumnCount, MaxColumns);
        if (csvValues.Count > MaxRows || requestedColumnCount > MaxColumns)
        {
            StatusTextChanged?.Invoke(this, $"CSV exceeds maximum size of {MaxRows} rows or {MaxColumns} columns. Further rows and columns have been dropped.");
        }

        var serializer = new CsvSerializer();
        var workbook = serializer.Deserialize(csvValues);
        CancelPendingCut();
        _workbookStore.SetCsvWorkbook(workbook);
        _firstRowIsHeader = isFirstRowHeader;

        foreach (var visibleCell in _visibleCells)
        {
            if (visibleCell.Key.Row == 0 && visibleCell.Value.Child is TextBlock textBlock)
            {
                textBlock.FontWeight = isFirstRowHeader
                    ? FontWeight.Bold
                    : FontWeight.Normal;
            }
        }

        SelectCellAt(0, 1);
        CellContentChanged?.Invoke(this, EventArgs.Empty);
    }
    
    public CellKey? GetSelectedCellKey()
        => _selectedCell switch
        {
            Border border => GetCellKey(border),
            _ => null
        };

    public string? GetSelectedCellText()
        => _selectedCell switch
        {
            Border border => GetFormattedCellText(border),
            _ => null
        };

    public CellValue? GetSelectedCellValue()
        => GetSelectedCellKey() switch
        {
            CellKey cellKey => _workbookStore.GetCellValue(cellKey),
            _ => null
        };

    private string GetColumnName(int index)
        => ColumnEncodingConverter.Encode(index) ?? "";

    private int ColumnNameToIndex(string columnName)
        => ColumnEncodingConverter.Decode(columnName) ?? 0;

    private bool IsInputKey(KeyEventArgs keyEvent)
    {
        // Do not accept modifier keys
        if (keyEvent.KeyModifiers.HasFlag(KeyModifiers.Control) ||
            keyEvent.KeyModifiers.HasFlag(KeyModifiers.Alt) ||
            keyEvent.KeyModifiers.HasFlag(KeyModifiers.Meta))
        {
            return false;
        }

        return !string.IsNullOrEmpty(keyEvent.KeySymbol);
    }

    private Style CreateTextBoxFocusStyle()
    {
        return new Style(selector => selector
            .OfType<TextBox>()
            .Class(":focus")
            .Descendant()
            .OfType<Border>()
            .Name("PART_BorderElement"))
        {
            Setters =
            {
                new Setter(Border.BorderBrushProperty,
                    new SolidColorBrush(Color.Parse("#252627"))),

                new Setter(Border.BorderThicknessProperty,
                    new Thickness(2)),
            }
        };
    }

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
