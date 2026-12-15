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

    public string? ReadError { get; private set; }
    public Exception? ReadException { get; private set; }

    public CsvReader(string delimiter = ",")
    {
        Delimiter = delimiter;
    }

    public string ReadCsv(string filePath, bool refresh = false)
    {
        var fullText = "";
        ReadError = null;
        ReadException = null;
        try
        {
            // Allow to open if it is already opened by another process
            using var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite
            );
            FilePath = filePath;

            FileName = Path.GetFileName(filePath).Replace(".csv", "", StringComparison.OrdinalIgnoreCase);
            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            using (var reader = new StreamReader(stream, utf8, detectEncodingFromByteOrderMarks: true))
            {
                fullText = reader.ReadToEnd();

                if (!refresh)
                {
                    var firstLine = fullText.Split(
                        new[] { "\r\n", "\n", "\r" },
                        StringSplitOptions.None
                    )[0];
                    Delimiter = ConfirmDelimiter(firstLine);
                }
            }
        }
        catch (DecoderFallbackException exception)
        {
            ReadError = exception.Message;
            ReadException = exception;
        }
        catch (IOException exception)
        {
            ReadError = exception.Message;
            ReadException = exception;
        }
        catch (UnauthorizedAccessException exception)
        {
            ReadError = exception.Message;
            ReadException = exception;
        }

        return fullText;
    }
    
    public List<List<string>> ParseCsv(string text)
    {
        return ParseCsv(text, Delimiter);
    }

    private List<List<string>> ParseCsv(string text, string delimiter)
    {
        var results = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();

        bool inQuotes = false;
        bool afterQuote = false;

        char delimiterCharacter = delimiter[0];

        for (int i = 0; i < text.Length; i++)
        {
            char character = text[i];

            if (inQuotes)
            {
                // Ignore qoutes
                if (character == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                        afterQuote = true;
                    }
                }
                else
                {
                    if(character == '\r' || character == '\n')
                    {
                        field.Append(' ');
                        if (character == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                            i++;
                    }
                    else
                    {
                        field.Append(character);
                    }
                }
            }
            else if (afterQuote)
            {
                if (character == delimiterCharacter)
                {
                    row.Add(field.ToString());
                    field.Clear();
                    afterQuote = false;
                }
                else if (character == '\r' || character == '\n')
                {
                    row.Add(field.ToString());
                    results.Add(row);

                    row = new List<string>();
                    field.Clear();
                    afterQuote = false;

                    if (character == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                        i++;
                }
            }
            else if (character == '"')
            {
                inQuotes = true;
            }
            else if (character == delimiterCharacter)
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if (character == '\r' || character == '\n')
            {
                row.Add(field.ToString());
                results.Add(row);

                row = new List<string>();
                field.Clear();

                if (character == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
            }
            else
            {
                field.Append(character);
            }
        }

        // Check if last field was appended
        if (field.Length > 0 || row.Count > 0 || afterQuote)
        {
            row.Add(field.ToString());
            results.Add(row);
        }
        Results = results;
        return results;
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

        var content = ReadCsv(FilePath, true);
        ParseCsv(content);
    }

    public string GetFileName()
    {
        return FileName;
    }

    public string GetFilePath()
    {
        return FilePath;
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
