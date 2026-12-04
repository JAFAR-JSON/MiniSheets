using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace MiniSheets.IO;

public class CsvReader
{
    private string Delimiter;
    private string FileName = "";
    private string FilePath = "";
    public List<List<string>> Results { get; private set; } = new List<List<string>>();

    public CsvReader(string delimiter = ",")
    {
        Delimiter = delimiter;
    }

    public List<List<string>> ReadCsv(string filePath)
    {
        Results = new List<List<string>>();
        bool isFirstLine = true;

        // Allow to open if it is already opened by another process
        using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite
        );

        FilePath = filePath;

        FileName = Path.GetFileName(filePath).Replace(".csv", "", StringComparison.OrdinalIgnoreCase);

        try
        {
            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            using (var reader = new StreamReader(stream, utf8))
            {
                while (!reader.EndOfStream)
                {
                    var line = reader.ReadLine();
                    if (line != null)
                    {
                        // Make a first line check to see the delimiter
                        if (isFirstLine)
                        {
                            Delimiter = ConfirmDelimiter(line);
                            isFirstLine = false;
                        }
                        var values = line.Split(Delimiter);
                        Results.Add(values.ToList());
                    }
                }
            }
        }
        catch (DecoderFallbackException exception)
        {
            Console.WriteLine($"Could not read \"{FileName}\" as UTF-8 text. {exception.Message}");
        }
        catch (IOException exception)
        {
            Console.WriteLine($"Could not read \"{FileName}\" as UTF-8 text. {exception.Message}");
        }

        
        return Results;
    }

    public string GetCsvCellValue(int row, int column)
    {
        if (row < 0 || row >= Results.Count)
        {
            return "";
        }
        if (column < 0 || column >= Results[row].Count)
        {
            return "";
        }
        return Results[row][column];
    }

    public async Task<string?> PickCsvFile()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return null;

        var storageProvider = desktop.MainWindow?.StorageProvider;

        if (storageProvider is null)
            return null;

        var files = await storageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Open CSV file",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("CSV files")
                    {
                        Patterns = new[] { "*.csv" }
                    }
                }
            });

        if (files.Count == 0)
            return null;

        var file = files[0];
        string filePath = file.Path.LocalPath;
        return filePath;
    }

    // Check the first line to get the correct delimiter
    private string ConfirmDelimiter(string line)
    {
        var commasCount = line.Count(c => c == ',');
        var tabsCount = line.Count(c => c == '\t');
        var semicolonsCount = line.Count(c => c == ';');

        if (tabsCount > commasCount && tabsCount > semicolonsCount)
        {
            return "\t";
        }
        else if (semicolonsCount > commasCount)
        {
            return ";";
        }
        else
        {
            return ",";
        }
    }

    public void RefreshCsvFile(string delimiter)
    {
        Delimiter = delimiter;
        Results.Clear();

        if (string.IsNullOrEmpty(FilePath))
            return;

        try
        {
            using (var reader = new StreamReader(FilePath, Encoding.UTF8))
            {
                while (!reader.EndOfStream)
                {
                    var line = reader.ReadLine();
                    if (line != null)
                    {
                        var values = line.Split(Delimiter);
                        Results.Add(values.ToList());
                    }
                }
            }
        }
        catch (DecoderFallbackException exception)
        {
            Console.WriteLine($"Could not read \"{FileName}\" as UTF-8 text. {exception.Message}");
        }
        catch (IOException exception)
        {
            Console.WriteLine($"Could not read \"{FileName}\" as UTF-8 text. {exception.Message}");
        }

    }

    public string GetFileName()
    {
        return FileName;
    }

    public string GetDelimiter()
    {
        return Delimiter;
    }

    public int GetRowCount()
    {
        return Results.Count;
    }

    public int GetColumnCount()
    {
        if (Results.Count == 0)
            return 0;
            
        return Results.Max(row => row.Count);
    }
}