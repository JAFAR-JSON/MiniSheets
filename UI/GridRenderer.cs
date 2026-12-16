using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using MiniSheets.Core.Model;
using MiniSheets.Shared;
using MiniSheets.State;
using Avalonia.Collections;
using Avalonia.Styling;
using Avalonia.Controls.Shapes;

namespace MiniSheets.UI;

public class GridRenderer
{
    private const double CellWidth = 110;
    private const double CellHeight = 30;
    private const int InitialRows = 20;
    private const int InitialColumns = 20;
    private const int MaxRows = 10000;
    private const int MaxColumns = 702;
    private const int ScrollBuffer = 5;
    private const int RowHeaderWidth = 45;

    private readonly Grid _grid;
    private readonly ScrollViewer _scrollViewer;
    private readonly Dictionary<CellKey, Border> _visibleCells;
    private readonly WorkbookStore _workbookStore;

    private int _renderedRows = InitialRows;
    private int _renderedColumns = InitialColumns;
    private const int BatchSize = 20;

    private double _lastOffsetX;
    private double _lastOffsetY;

    private bool _isUpdatingScroll;

    public Border? SelectedCell { get; set; }
    public Border? EditingCell { get; set; }

    public GridRenderer(Grid grid, ScrollViewer scrollViewer, Dictionary<CellKey, Border> visibleCells,WorkbookStore workbookStore)
    {
        _grid = grid;
        _scrollViewer = scrollViewer;
        _visibleCells = visibleCells;
        _workbookStore = workbookStore;
    }

    public void Initialize()
    {
        // The first grid row contains the column headers.
        for (int column = 0; column <= _renderedColumns; column++)
            _grid.Children.Add(CreateColumnHeader(column));

        // The first grid column contains the row headers.
        for (int row = 0; row < _renderedRows; row++)
            _grid.Children.Add(CreateRowHeader(row));
    }

    public void InitializeCells(Func<CellKey, Border> createCell)
    {
        for (int row = 1; row <= InitialRows; row++)
        {
            for (int column = 0; column < InitialColumns; column++)
                EnsureCellVisible(new CellKey(column, row), createCell);
        }
    }

    public Border CreateCell(CellKey cellKey, bool isHeader, bool isPendingCut)
    {
        var cell = new Border
        {
            Background = GetCellFill(cellKey),
            Child = new TextBlock
            {
                Text = _workbookStore.GetFormattedCellText(cellKey),
                FontSize = 14,
                FontWeight = isHeader ? FontWeight.Bold : FontWeight.Normal,
                Foreground = GetCellForeground(cellKey),
                Padding = new Thickness(4, 0, 0, 0),
                TextAlignment = TextAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left
            },
            Focusable = true
        };

        Grid.SetRow(cell, cellKey.Row);
        Grid.SetColumn(cell, cellKey.Column + 1);
        if (isPendingCut)
            ApplyCutCellBorder(cell);
        else
            ResetCellBorder(cell);

        return cell;
    }

    public TextBlock CreateCellTextBlock(string text)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = 14,
            TextAlignment = TextAlignment.Left,
            Padding = new Thickness(4, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left
        };
    }

    public Style CreateTextBoxFocusStyle(CellKey cellKey)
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
                new Setter(Border.BackgroundProperty, GetCellFill(cellKey)),
                new Setter(Border.BorderBrushProperty,
                    new SolidColorBrush(Color.Parse("#252627"))),
                new Setter(Border.BorderThicknessProperty, new Thickness(2))
            }
        };
    }

    public void RefreshCell(
        CellKey cellKey,
        Border cell,
        bool isSelected,
        bool isPendingCut,
        string? textOverride = null)
    {
        cell.Background = GetCellFill(cellKey);
        UpdateCellBorder(cell, isSelected, isPendingCut);

        if (cell.Child is TextBox textBox)
        {
            textBox.Text = _workbookStore.GetRawCellText(cellKey);
            textBox.Background = GetCellFill(cellKey);
            textBox.Foreground = GetCellForeground(cellKey);
            RemoveErrorIndicator(cell);
            return;
        }

        bool hasError = _workbookStore.GetCellValue(cellKey) is CellValue.Error;

        if (hasError)
            CreateErrorIndicator(cell);
        else
            RemoveErrorIndicator(cell);

        TextBlock? textBlock = FindTextBlock(cell.Child);

        if (textBlock == null)
            return;

        textBlock.Text = textOverride ?? _workbookStore.GetFormattedCellText(cellKey);
        textBlock.Foreground = GetCellForeground(cellKey);
    }

    private static TextBlock? FindTextBlock(Control? control)
    {
        if (control is TextBlock textBlock)
            return textBlock;

        if (control is Panel panel)
        {
            foreach (var child in panel.Children)
            {
                var found = FindTextBlock(child);
                if (found != null)
                    return found;
            }
        }

        return null;
    }

    private void CreateErrorIndicator(Border cell)
    {
        Grid? container = GetOrCreateContainer(cell);
        if (container == null || HasErrorTriangle(container))
            return;

        var triangle = new Polygon
        {
            Points = new Points { new Point(0, 0), new Point(8, 0), new Point(0, 8) },
            Fill = Brushes.Red,
            Width = 8,
            Height = 8,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = true
        };

        triangle.PointerEntered += (_, _) =>
        {
            var cellKey = GetCellKey(cell);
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
                    _ => ""
                };

                ToolTip.SetTip(triangle, tooltipMessage);
                ToolTip.SetShowDelay(triangle, 1000);
            }
        };

        triangle.PointerExited += (_, _) =>
        {
            ToolTip.SetTip(triangle, null);
        };

        container.Children.Add(triangle);
    }

    private Grid? GetOrCreateContainer(Border cell)
    {
        if (cell.Child is Grid existingGrid)
            return existingGrid;

        if (cell.Child is TextBlock textBlock)
        {
            var grid = new Grid();
            cell.Child = null;
            grid.Children.Add(textBlock);
            cell.Child = grid;
            return grid;
        }

        return null;
    }

    private static bool HasErrorTriangle(Grid grid)
    {
        return grid.Children.OfType<Polygon>().Any();
    }

    private static void RemoveErrorIndicator(Border cell)
    {
        if (cell.Child is not Grid container)
            return;

        var triangle = container.Children.OfType<Polygon>().FirstOrDefault();

        if (triangle != null)
            container.Children.Remove(triangle);

        var remaining = container.Children.ToList();

        if (remaining.Count == 1)
        {
            var content = remaining[0];
            container.Children.Remove(content);
            cell.Child = content;
        }
    }

    public IBrush GetCellFill(CellKey cellKey)
    {
        string fill = _workbookStore.GetCellStyle(cellKey)?.Fill ?? "#FFFFFF";
        return new SolidColorBrush(Color.Parse(fill));
    }

    public IBrush GetCellForeground(CellKey cellKey)
    {
        string foregroundColor =
            _workbookStore.GetCellValue(cellKey) is CellValue.Error
                ? "#B00020"
                : _workbookStore.GetCellStyle(cellKey)?.TextColor ?? "#000000";
        return new SolidColorBrush(Color.Parse(foregroundColor));
    }

    public void ResetCellBorder(Border cell)
    {
        if (_workbookStore.GetCellStyle(GetCellKey(cell))?.HasBorders == true)
        {
            cell.BorderBrush = Brushes.Black;
            cell.BorderThickness = new Thickness(1.2);
        }
        else
        {
            cell.BorderBrush = new SolidColorBrush(Color.Parse("#83878da8"));
            cell.BorderThickness = new Thickness(0.6);
        }
    }

    public void UpdateCellBorder(Border cell, bool isSelected, bool isPendingCut)
    {
        if (isPendingCut)
        {
            ApplyCutCellBorder(cell);
            return;
        }

        RemoveCutCellBorder(cell);
        if (isSelected)
        {
            cell.BorderBrush = new SolidColorBrush(Color.Parse("#252627"));
            cell.BorderThickness = new Thickness(2);
        }
        else
        {
            ResetCellBorder(cell);
        }
    }

    public void ApplyCutCellBorder(Border cell)
    {
        cell.BorderThickness = new Thickness(0);
        if (cell.Child is Grid existingGrid &&
            existingGrid.Children.OfType<Rectangle>().Any())
            return;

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
            return;

        Control? content = grid.Children.FirstOrDefault(child => child is not Rectangle);
        if (content != null)
            grid.Children.Remove(content);
        cell.Child = content;
    }

    public static CellKey GetCellKey(Border cell)
        => new(Grid.GetColumn(cell) - 1, Grid.GetRow(cell));

    public Border? GetVisibleCell(CellKey cellKey)
        => _visibleCells.TryGetValue(cellKey, out var cell) ? cell : null;

    public Border EnsureCellVisible(CellKey cellKey, Func<CellKey, Border> createCell)
    {
        if (_visibleCells.TryGetValue(cellKey, out var existingCell))
            return existingCell;

        var cell = createCell(cellKey);
        _grid.Children.Add(cell);
        _visibleCells.Add(cellKey, cell);
        return cell;
    }

    public void RemoveVisibleCell(CellKey key)
    {
        if (!_visibleCells.TryGetValue(key, out var cell))
            return;

        if (cell == SelectedCell || cell == EditingCell)
            return;

        _grid.Children.Remove(cell);
        _visibleCells.Remove(key);
    }

    private void AddRows(int count)
    {
        for (int i = 0; i < count; i++)
        {
            _grid.RowDefinitions.Add(
                new RowDefinition(new GridLength(CellHeight)));

            _renderedRows++;
        }
    }

    private void AddColumns(int count)
    {
        for (int i = 0; i < count; i++)
        {
            int columnIndex = _renderedColumns + 1;

            _grid.ColumnDefinitions.Add(
                new ColumnDefinition(new GridLength(CellWidth)));

            _grid.Children.Add(CreateColumnHeader(columnIndex));
            _renderedColumns++;
        }
    }

    public void OnScrollChanged()
    {
        if (_isUpdatingScroll ||
            _scrollViewer.Viewport.Height <= 0 ||
            _scrollViewer.Viewport.Width <= 0)
            return;

        int requiredRows = Math.Min(
            MaxRows,
            (int)Math.Ceiling(
                (_scrollViewer.Offset.Y + _scrollViewer.Viewport.Height) / CellHeight)
            + ScrollBuffer);

        int requiredColumns = Math.Min(
            MaxColumns,
            (int)Math.Ceiling(
                (_scrollViewer.Offset.X + _scrollViewer.Viewport.Width - RowHeaderWidth)
                / CellWidth)
            + ScrollBuffer);

        _isUpdatingScroll = true;

        try
        {
            // Expand the grid when scrolling down or right.
            while (_renderedRows < requiredRows)
            {
                AddRows(Math.Min(
                    BatchSize,
                    requiredRows - _renderedRows));
            }

            while (_renderedColumns < requiredColumns)
            {
                AddColumns(Math.Min(
                    BatchSize,
                    requiredColumns - _renderedColumns));
            }

            // Shrink the grid when scrolling up or left.
            if (_scrollViewer.Offset.X < _lastOffsetX)
                RemoveColumnsTo(requiredColumns);

            if (_scrollViewer.Offset.Y < _lastOffsetY)
                RemoveRowsTo(requiredRows);

            _grid.InvalidateMeasure();
            _grid.InvalidateArrange();
        }
        finally
        {
            _isUpdatingScroll = false;
        }

        _lastOffsetX = _scrollViewer.Offset.X;
        _lastOffsetY = _scrollViewer.Offset.Y;

        VirtualizeVisibleCells();
    }

    private void RemoveColumnsTo(int columnCount)
    {
        columnCount = Math.Max(InitialColumns, columnCount);

        if (columnCount >= _renderedColumns)
            return;

        // Remove cells outside the remaining columns.
        foreach (var key in _visibleCells.Keys
                    .Where(key => key.Column >= columnCount)
                    .ToList())
        {
            RemoveVisibleCell(key);
        }

        // Remove column headers outside the remaining columns.
        foreach (var header in _grid.Children
                    .OfType<Border>()
                    .Where(cell =>
                        Grid.GetRow(cell) == 0 &&
                        Grid.GetColumn(cell) > columnCount)
                    .ToList())
        {
            _grid.Children.Remove(header);
        }

        // Keep column zero for the row headers.
        while (_grid.ColumnDefinitions.Count > columnCount + 1)
        {
            _grid.ColumnDefinitions.RemoveAt(
                _grid.ColumnDefinitions.Count - 1);
        }

        _renderedColumns = columnCount;
    }

    private void RemoveRowsTo(int rowCount)
    {
        rowCount = Math.Max(InitialRows, rowCount);

        if (rowCount >= _renderedRows)
            return;

        // Remove cells outside the remaining rows.
        foreach (var key in _visibleCells.Keys
                    .Where(key => key.Row > rowCount)
                    .ToList())
        {
            RemoveVisibleCell(key);
        }

        // Remove row headers outside the remaining rows.
        foreach (var header in _grid.Children
                    .OfType<Border>()
                    .Where(cell =>
                        Grid.GetColumn(cell) == 0 &&
                        Grid.GetRow(cell) > rowCount)
                    .ToList())
        {
            _grid.Children.Remove(header);
        }

        // Keep row zero for the column headers.
        while (_grid.RowDefinitions.Count > rowCount + 1)
        {
            _grid.RowDefinitions.RemoveAt(
                _grid.RowDefinitions.Count - 1);
        }

        _renderedRows = rowCount;
    }

    public void VirtualizeVisibleCells()
    {
        var range = GetVisibleRange();

        // Remove cells and row headers outside the visible range.
        foreach (var cell in _grid.Children.OfType<Border>().ToList())
        {
            int row = Grid.GetRow(cell) - 1;
            int column = Grid.GetColumn(cell);

            if (row < 0)
                continue;

            if (column > 0 &&
                (row < range.FirstRow || row >= range.LastRow ||
                 column < range.FirstColumn || column > range.LastColumn))
            {
                RemoveVisibleCell(new CellKey(column - 1, row + 1));
            }
            else if (column == 0 &&
                     (row < range.FirstRow || row >= range.LastRow))
            {
                _grid.Children.Remove(cell);
            }
        }

        // Ensure that row headers exist for the visible rows.
        for (int row = range.FirstRow; row < range.LastRow; row++)
        {
            bool headerExists = _grid.Children.OfType<Border>().Any(cell =>
                Grid.GetRow(cell) == row + 1 && Grid.GetColumn(cell) == 0);

            if (!headerExists)
                _grid.Children.Add(CreateRowHeader(row));
        }
    }

    public List<CellKey> GetMissingVisibleCells()
    {
        var range = GetVisibleRange();
        var missingCells = new List<CellKey>();

        for (int row = range.FirstRow; row < range.LastRow; row++)
        {
            for (int column = range.FirstColumn; column <= range.LastColumn; column++)
            {
                var key = new CellKey(column - 1, row + 1);

                if (!_visibleCells.ContainsKey(key))
                    missingCells.Add(key);
            }
        }

        return missingCells;
    }

    public void ScrollToCell(CellKey cellKey)
    {
        double cellLeft = RowHeaderWidth + cellKey.Column * CellWidth;
        double cellRight = cellLeft + CellWidth;

        double cellTop = cellKey.Row * CellHeight;
        double cellBottom = cellTop + CellHeight;

        double horizontalOffset = _scrollViewer.Offset.X;
        double verticalOffset = _scrollViewer.Offset.Y;

        // Only scroll horizontally if the cell is outside the viewport.
        if (cellLeft < horizontalOffset)
            horizontalOffset = cellLeft;
        else if (cellRight > horizontalOffset + _scrollViewer.Viewport.Width)
            horizontalOffset = cellRight - _scrollViewer.Viewport.Width;

        // Only scroll vertically if the cell is outside the viewport.
        if (cellTop < verticalOffset)
            verticalOffset = cellTop;
        else if (cellBottom > verticalOffset + _scrollViewer.Viewport.Height)
            verticalOffset = cellBottom - _scrollViewer.Viewport.Height;

        _scrollViewer.Offset = new Vector(
            Math.Max(0, horizontalOffset),
            Math.Max(0, verticalOffset));
    }

   public void EnsureRenderedThrough(int row, int column)
    {
        if (row < 1 || row > MaxRows ||
            column < 1 || column > MaxColumns)
            return;

        if (_renderedRows >= row && _renderedColumns >= column)
            return;

        if (_renderedRows < row)
            AddRows(row - _renderedRows);

        if (_renderedColumns < column)
            AddColumns(column - _renderedColumns);

        _grid.InvalidateMeasure();
    }

    private (int FirstRow, int LastRow, int FirstColumn, int LastColumn) GetVisibleRange()
    {
        int firstRow = Math.Max(
            0,
            (int)Math.Floor(_scrollViewer.Offset.Y / CellHeight) - ScrollBuffer);

        int lastRow = Math.Min(
            _renderedRows,
            (int)Math.Ceiling(
                (_scrollViewer.Offset.Y + _scrollViewer.Viewport.Height) / CellHeight)
            + ScrollBuffer);

        int firstColumn = Math.Max(
            1,
            (int)Math.Floor(
                (_scrollViewer.Offset.X - RowHeaderWidth) / CellWidth)
            - ScrollBuffer + 1);

        int lastColumn = Math.Min(
            _renderedColumns,
            (int)Math.Ceiling(
                (_scrollViewer.Offset.X + _scrollViewer.Viewport.Width - RowHeaderWidth)
                / CellWidth) + ScrollBuffer);

        return (firstRow, lastRow, firstColumn, lastColumn);
    }

    private Border CreateColumnHeader(int columnIndex)
    {
        var header = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#f3f4f6")),
            BorderBrush = new SolidColorBrush(Color.Parse("#83878da8")),
            BorderThickness = new Thickness(0.6),
            Child = new TextBlock
            {
                Text = columnIndex == 0 ? "" : GetColumnName(columnIndex - 1),
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.Parse("#374151")),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            }
        };

        Grid.SetRow(header, 0);
        Grid.SetColumn(header, columnIndex);

        return header;
    }

    private Border CreateRowHeader(int rowIndex)
    {
        var header = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#f3f4f6")),
            BorderBrush = new SolidColorBrush(Color.Parse("#83878da8")),
            BorderThickness = new Thickness(0.6),
            Child = new TextBlock
            {
                Text = (rowIndex + 1).ToString(),
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.Parse("#374151")),
                Padding = new Thickness(4, 0, 0, 0),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            }
        };

        Grid.SetRow(header, rowIndex + 1);
        Grid.SetColumn(header, 0);

        return header;
    }

    private static string GetColumnName(int index)
        => ColumnEncodingConverter.Encode(index) ?? "";
}
