using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using MiniSheets.Platform;
using MiniSheets.IO;
using MiniSheets.Shared;
using MiniSheets.UI;
using MiniSheets.UI.Models;

public class ImportCSVScreen : Window
{
    private ComboBox? delimiterComboBox;
    private CheckBox? hasHeadersCheckBox;

    private const double PreviewCellHeight = 25;
    private readonly CsvReader? _csvReader;
    private readonly GridView _gridView;
    
    private Grid? _grid;
    private ScrollViewer? _scrollViewer;
    private ContentControl? _previewHost;
    private TextBlock? _secondInfoTextBlock;
    private TextBlock? _infoTextBlock;

    public ImportCSVScreen(CsvReader? csvReader, GridView gridView)
    {
        _csvReader = csvReader;
        _gridView = gridView;

        Title = "Import CSV";
        Width = 560;
        Height = 200;

        MinWidth = 560;
        MaxWidth = 600;
        MinHeight = 200;
        MaxHeight = 500;

        Icon = null;
        CanMinimize = false;
        CanMaximize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var mainGrid = new Grid
        {
            Margin = new Thickness(15, 12, 15, 10),
            RowDefinitions = new RowDefinitions("Auto, Auto, Auto, Auto, Auto")
        };

        var delimiterPanel = CreateDelimiterPanel();

        int rows = _csvReader?.GetRowCount() ?? 0;
        rows = Math.Min(rows, 10);

        Height += rows * PreviewCellHeight;

        // Preview heading
        _infoTextBlock = new TextBlock
        {
            Text = $"Preview (first {rows} rows)",
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 6),
            VerticalAlignment = VerticalAlignment.Center
        };

        // Preview grid
        _previewHost = new ContentControl { Content = CreatePreviewGrid() };

        _secondInfoTextBlock = CreateSecondTextBlock();

        var buttonPanel = CreateButtonsPanel();

        // Assemble layout
        Grid.SetRow(delimiterPanel, 0);
        Grid.SetRow(_infoTextBlock, 1);
        Grid.SetRow(_previewHost, 2);
        Grid.SetRow(_secondInfoTextBlock, 3);
        Grid.SetRow(buttonPanel, 4);

        mainGrid.Children.Add(delimiterPanel);
        mainGrid.Children.Add(_infoTextBlock);
        mainGrid.Children.Add(_previewHost);
        mainGrid.Children.Add(_secondInfoTextBlock);
        mainGrid.Children.Add(buttonPanel);

        Content = mainGrid;
    }
    
    private TextBlock CreateSecondTextBlock()
    {
        var fileName = _csvReader?.GetFileName();
        var rowCount = _csvReader?.GetRowCount();
        var columnCount = _csvReader?.GetColumnCount();

        // Information about the imported sheet
        var secondInfoTextBlock = new TextBlock
        {
            Text = $"Will create sheet \"{fileName}\" with {rowCount} rows and {columnCount} columns.",
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12),
            VerticalAlignment = VerticalAlignment.Center
        };
        return secondInfoTextBlock;
    }

    private StackPanel CreateDelimiterPanel()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Margin = new Thickness(0, 0, 0, 12),
            VerticalAlignment = VerticalAlignment.Center
        };

        var delimiter = _csvReader?.GetDelimiter() ?? ",";
        var delimiterIndex = delimiter switch
        {
            "," => 0,
            ";" => 1,
            "\t" => 2,
            _ => 0
        };

        var label = new TextBlock
        {
            Text = $"Delimiter: ",
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };

        delimiterComboBox = new ComboBox
        {
            Width = 140,
            Height = 24,
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 0),
            ItemsSource = new[]
            {
                "Comma",
                "Semicolon",
                "Tab"
            },
            SelectedIndex = delimiterIndex
        };

        delimiterComboBox.SelectionChanged += (_, _) =>
        {
            ChangeDelimiter();
        };

        hasHeadersCheckBox = new CheckBox
        {
            Content = new TextBlock
            {
                Text = "First row is header",
                Margin = new Thickness(5, 0, 0, 0),
                FontSize = 11
            },
            Padding = new Thickness(0),
            Margin = new Thickness(18, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };

        panel.Children.Add(label);
        panel.Children.Add(delimiterComboBox);
        panel.Children.Add(hasHeadersCheckBox);

        return panel;
    }

    private void ChangeDelimiter()
    {
        if (_csvReader == null)
                return;

        char selectedDelimiter = delimiterComboBox?.SelectedIndex switch
        {
            0 => ',',
            1 => ';',
            2 => '\t',
            _ => ','
        };

        _csvReader.RefreshCsvFile(selectedDelimiter.ToString());
        if (_previewHost != null)
        {
            _previewHost.Content = CreatePreviewGrid();

            var fileName = _csvReader?.GetFileName();
            var rowCount = _csvReader?.GetRowCount();
            var columnCount = _csvReader?.GetColumnCount();
            _secondInfoTextBlock?.Text = $"Will create sheet \"{fileName}\" with {rowCount} rows and {columnCount} columns.";
            _infoTextBlock?.Text = $"Preview (first {Math.Min(rowCount ?? 0, 10)} rows)";
         }
    }

    private Control CreatePreviewGrid()
    {
        var rowCount = _csvReader?.GetRowCount() ?? 1;
        rowCount = Math.Min(rowCount, 10);
        if (rowCount == 0)
        {
            rowCount = 1;
        }
        int rowsWithHeader = rowCount + 1;

        int columnCount = _csvReader?.GetColumnCount() ?? 0;
        int maxColumns = 702;
        int minPreviewColumns = 3;
        if (columnCount < minPreviewColumns)
        {
            columnCount = 3;
        }
        // Max column case
        else if (columnCount > maxColumns)
        {
            columnCount = 702;
        }

        _grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions(
                "40, " + string.Join(", ", Enumerable.Repeat("110", columnCount))),
            RowDefinitions = new RowDefinitions(
                string.Join(", ", Enumerable.Repeat(
                    PreviewCellHeight.ToString(),
                    rowsWithHeader)))
        };

        _scrollViewer = new ScrollViewer
        {
            Margin = new Thickness(0, 0, 0, 12),
            Content = _grid,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Height = rowsWithHeader * PreviewCellHeight
        };

        for (int column = 0; column <= columnCount; column++)
        {
            string header = column == 0
                ? ""
                : ColumnEncodingConverter.Encode(column - 1) ?? "";

            var cell = CreatePreviewCell(header, isHeader: true);
            Grid.SetRow(cell, 0);
            Grid.SetColumn(cell, column);

            _grid.Children.Add(cell);
        }

        for (int row = 1; row <= rowCount; row++)
        {
            for (int column = 0; column <= columnCount; column++)
            {
                // First column contains row numbers.
                string text = column == 0 ? row.ToString() : "";
                if (_csvReader != null && text == "")
                {
                    text = _csvReader.GetCsvCellValue(row - 1, column - 1);
                }

                // If last row, show multiple dots, the rest cells are empty
                if (row == 10 && column == 0)
                {
                    text = "…";
                }
                else if (row == 10 && column > 0)
                {
                    text = "";
                }

                var cell = CreatePreviewCell(text, isHeader: column == 0);

                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, column);

                _grid.Children.Add(cell);
            }
        }

        return _scrollViewer;
    }

    private static Border CreatePreviewCell(string text, bool isHeader)
    {
        return new Border
        {
            Background = isHeader
                ? new SolidColorBrush(Color.Parse("#f3f4f6"))
                : Brushes.White,

            BorderBrush = new SolidColorBrush(Color.Parse("#83878da8")),
            BorderThickness = new Thickness(0.6),

            Child = new TextBlock
            {
                Text = text,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.Parse("#374151")),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            }
        };
    }

    public StackPanel CreateButtonsPanel()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };

        var cancelButton = new Button
        {
            Content = "Cancel",
            MinWidth = 48,
            Height = 25,
            FontSize = 12,
            Padding = new Thickness(10, 2)
        };

        cancelButton.Click += (_, _) => Close();

        int rowCount = _csvReader?.GetRowCount() ?? 0;
        int columnCount = _csvReader?.GetColumnCount() ?? 0;

        var importButton = new Button
        {
            Content = "Import",
            MinWidth = 48,
            Height = 25,
            FontSize = 12,
            Padding = new Thickness(10, 2)
        };

        // Do not allow import if the file is empty
        bool hasData = false;

        for (int row = 0; row < rowCount; row++)
        {
            for (int column = 0; column < columnCount; column++)
            {
                string cellValue = _csvReader?.GetCsvCellValue(row, column) ?? "";

                if (!string.IsNullOrWhiteSpace(cellValue))
                {
                    hasData = true;
                    break;
                }
            }
        }

        if (!hasData)
        {
            importButton.IsEnabled = false;
        }

        importButton.Click += (_, _) =>
        {
            bool isFirstRowHeader = hasHeadersCheckBox?.IsChecked ?? false;

            if (_csvReader != null)
            {
                _gridView.ImportCsvValues(_csvReader.Results, isFirstRowHeader);
                string filePath = _csvReader.GetFilePath();
                new Logger().Log(LoggerErrorLevel.INFO, $"Imported {filePath}");
                Close();

                // Needs to be fixed in the future inside the GridView.cs (M-09)
                // if (cutAtLimits)
                // {
                //     new Logger().Log(LoggerErrorLevel.WARN, $"CSV data cut at the limits ({filePath})");
                //     if (TopLevel.GetTopLevel(_gridView) is Window owner)
                //         await new MessageBox(MessageBoxEnum.ImportCut, fileName).ShowDialog<string?>(owner);
                // }
            }
        };

        panel.Children.Add(cancelButton);
        panel.Children.Add(importButton);

        return panel;
    }
}
