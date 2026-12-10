using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using MiniSheets.Core.Model;
using MiniSheets.IO;

namespace MiniSheets.State;

// public class WorkbookFile
// {
//     private readonly Workbook _workbook;
//     private readonly WorkbookSerializer _workbookSerializer;
//
//     public string? FilePath { get; private set; }
//     public bool IsDirty { get; private set; }
//
//     public string FileName => FilePath == null ? "Untitled" : Path.GetFileName(FilePath);
//
//     public WorkbookFile(Workbook workbook, WorkbookSerializer workbookSerializer)
//     {
//         _workbook = workbook;
//         _workbookSerializer = workbookSerializer;
//     }
//
//     public void New()
//     {
//         FilePath = null;
//         IsDirty = false;
//     }
//
//     public Workbook Open(string path)
//     {
//         var text = FileService.Load(path);
//         var workbook = _workbookSerializer.Deserialize(text);
//
//         FilePath = path;
//         IsDirty = false;
//
//         return workbook;
//     }
//
//     public void Save(string path)
//     {
//         _workbook.ModifiedAt = DateTime.UtcNow;
//         var text = _workbookSerializer.Serialize(_workbook);
//         FileService.Save(path, text);
//
//         FilePath = path;
//         IsDirty = false;
//     }
//
//     public void MarkDirty()
//     {
//         IsDirty = true;
//     }
// }
// public class WorkbookFile
// {
//     private readonly Workbook _workbook;
//     private readonly FileService _fileService = new();
//
//     public string? FilePath { get; private set; }
//     public bool IsDirty { get; private set; }
//
//     public string FileName => FilePath == null ? "Untitled" : Path.GetFileName(FilePath);
//
//     public WorkbookFile(Workbook workbook)
//     {
//         _workbook = workbook;
//     }
//
//     public void New()
//     {
//         FilePath = null;
//         IsDirty = false;
//     }
//
//     public Workbook Open(string path)
//     {
//         var workbook = _fileService.Open(path);
//         FilePath = path;
//         IsDirty = false;
//         return workbook;
//     }
//
//     public void Save(string path)
//     {
//         FilePath = path;
//         _fileService.Save(_workbook, path);
//         IsDirty = false;
//     }
//
//     public void MarkDirty()
//     {
//         IsDirty = true;
//     }
//
//     public async Task<string?> PickSaveFile()
//     {
//         var storageProvider = GetStorageProvider();
//         if (storageProvider == null)
//             return null;
//
//         var file = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
//         {
//             Title = "Save as",
//             DefaultExtension = "msheet",
//             SuggestedFileName = "Untitled",
//             FileTypeChoices = new[]
//             {
//                 new FilePickerFileType("MiniSheets files") { Patterns = new[] { "*.msheet" } }
//             }
//         });
//
//         return file?.TryGetLocalPath();
//     }
//
//     public async Task<string?> PickOpenFile()
//     {
//         var storageProvider = GetStorageProvider();
//         if (storageProvider == null)
//             return null;
//
//         var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
//         {
//             Title = "Open",
//             AllowMultiple = false,
//             FileTypeFilter = new[]
//             {
//                 new FilePickerFileType("MiniSheets files") { Patterns = new[] { "*.msheet" } }
//             }
//         });
//
//         if (files.Count == 0)
//             return null;
//
//         return files[0].TryGetLocalPath();
//     }
//
//     private static IStorageProvider? GetStorageProvider()
//     {
//         if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
//             return null;
//
//         return desktop.MainWindow?.StorageProvider;
//     }
// }
