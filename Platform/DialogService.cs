using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace MiniSheets.Platform;

public static class DialogService
{
    public static async Task<string?> PickSaveFile(string fileName)
    {
        var storageProvider = GetStorageProvider();
        if (storageProvider == null)
            return null;

        var file = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save as",
            DefaultExtension = "msheet",
            SuggestedFileName = fileName,
            FileTypeChoices = new[]
            {
                new FilePickerFileType("MiniSheets files") { Patterns = new[] { "*.msheet" } }
            }
        });

        return file?.TryGetLocalPath();
    }

    public static async Task<string?> PickOpenFile()
    {
        var storageProvider = GetStorageProvider();
        if (storageProvider == null)
            return null;

        var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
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

    private static IStorageProvider? GetStorageProvider()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return null;

        return desktop.MainWindow?.StorageProvider;
    }
}
