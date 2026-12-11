using System.Text;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using MiniSheets.Core.Model;

namespace MiniSheets.IO;

public class CsvWriter
{
    private string Delimiter;

    public CsvWriter(string delimiter = ",")
    {
        Delimiter = delimiter;
    }

    public void WriteCsv(string filePath, string fileName, Sheet sheet)
    {
        var data = new List<List<string>>();
        var populatedCells = sheet.Cells
            .Where(cell => cell.Value.Value is not CellValue.Empty);

        foreach (var cell in populatedCells)
        {
            var rowIndex = cell.Key.Row - 1;
            var columnIndex = cell.Key.Column;
            Console.WriteLine($"DEBUG: Writing cell at Row: {rowIndex + 1}, Column: {columnIndex}, Value: {cell.Value}");

            while (data.Count <= rowIndex)
            {
                data.Add(new List<string>());
            }

            // Add a new empty value to the row
            while (data[rowIndex].Count <= columnIndex)
            {
                data[rowIndex].Add("");
            }

            data[rowIndex][columnIndex] = cell.Value.Value switch
            {
                CellValue.Number number => number.Value.ToString(),
                CellValue.Text text => text.Value,
                CellValue.Bool boolean => boolean.Value.ToString(),
                CellValue.Decimal decimalValue => decimalValue.Value.ToString(),
                CellValue.Date date => date.Value.ToString(),
                CellValue.Error error => error.Value.ToString(),
                CellValue.Empty => "",
                _ => ""
            };
        }

        try
        {
            using var stream = new FileStream(
                filePath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.ReadWrite
            );

            using var writer = new StreamWriter(stream, new UTF8Encoding(true));
            writer.NewLine = "\r\n";

            foreach (var row in data)
            {
                var line = string.Join(Delimiter, row.Select(EscapeField));
                writer.WriteLine(line);
            }
            sheet.Name = fileName;
        }
        catch (IOException ex)
        {
            // Change this to message box pop up later
            Console.WriteLine($"Could not export to \"{fileName}\": {ex.Message}");
        }
    }

    private string EscapeField(string field)
    {
        if (!field.Contains(Delimiter) && !field.Contains('"') && !field.Contains('\n') && !field.Contains('\r'))
            return field;

        // Wrap delimiter and other characters in qoutes
        return $"\"{field.Replace("\"", "\"\"")}\"";
    }

    public async Task<(string path, string fileName)?> PickFileLocation()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return null;

        var storageProvider = desktop.MainWindow?.StorageProvider;

        if (storageProvider is null)
            return null;

        var file = await storageProvider.SaveFilePickerAsync(
            new FilePickerSaveOptions
            {
                Title = "Save CSV file",
                FileTypeChoices = new List<FilePickerFileType>
                {
                    new FilePickerFileType("CSV files")
                    {
                        Patterns = new[] { "*.csv" }
                    }
                },
                DefaultExtension = ".csv"
            });

        if (file is null)
            return null;

        return (file.Path.LocalPath, file.Name);
    }
}
