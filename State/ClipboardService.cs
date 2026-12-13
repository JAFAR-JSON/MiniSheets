using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Avalonia.Input.Platform;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Avalonia.Input;
using MiniSheets.Core.Model;
using MiniSheets.Core.Formula;

namespace MiniSheets.State;

public class Clipboard
{
    public string RawInput { get; private set; } = string.Empty;
    public CellStyle? Style { get; private set; }
    public CellKey SourceCell { get; private set; }
    public ClipboardOperation Operation { get; private set; }

    public static IClipboard? Get()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: { } window }) {
            return window.Clipboard;

        }
        else if (Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime { MainView: { } mainView }) {
            if (TopLevel.GetTopLevel(mainView) is TopLevel topLevel) {
                return topLevel.Clipboard;
            }
        }

        return null;
    }

    public async Task<bool> CopyAsync(string text, CellStyle? style, CellKey sourceCell, ClipboardOperation operation)
    {
        var clipboard = Get();

        if (clipboard == null)
            return false;

        var data = new DataTransfer();
        data.Add(DataTransferItem.CreateText(text));

        await clipboard.SetDataAsync(data);

        await clipboard.FlushAsync();
        RawInput = text;
        Style = style;
        SourceCell = sourceCell;
        Operation = operation;
        return true;
    }

    public async Task<ClipboardResults> PasteAsync()
    {
        var clipboard = Get();
        if (clipboard == null)
            return new ClipboardResults();

        var clipboardText = await clipboard.TryGetTextAsync();
        bool isInternal = clipboardText == RawInput;

        return new ClipboardResults
        {
            RawInput = clipboardText ?? string.Empty,
            Style = isInternal ? Style : null,
            IsInternal = isInternal,
            SourceCell = SourceCell,
            Operation = Operation
        };
    }

    public void ClearInternal()
    {
        RawInput = string.Empty;
        Style = null;
        SourceCell = new CellKey(0, 1);
        Operation = ClipboardOperation.Copy;;
    }

    public async Task ClearAsync()
    {
        var clipboard = Get();
        if (clipboard != null)
            await clipboard.ClearAsync();

        ClearInternal();
    }
}
