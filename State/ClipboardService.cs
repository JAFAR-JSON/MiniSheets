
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
    public WorkbookStore _workbookStore;

    public CellKey? PendingCutCellKey =>
        Operation == ClipboardOperation.Cut ? SourceCell : null;

    public event EventHandler<CellKey>? PendingCutChanged;

    public Clipboard(WorkbookStore workbookStore)
    {
        _workbookStore = workbookStore;
    }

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

    public async Task CopyCellAsync(CellKey sourceCell)
    {
        CancelPendingCut();

        string rawInput = _workbookStore.GetRawCellText(sourceCell);
        CellStyle? style = _workbookStore.GetCellStyle(sourceCell);

        if (await SetClipboardTextAsync(rawInput))
        {
            RawInput = rawInput;
            Style = style;
            SourceCell = sourceCell;
            Operation = ClipboardOperation.Copy;
        }
    }

    private async Task<bool> SetClipboardTextAsync(string text)
    {
        var clipboard = Get();

        if (clipboard == null)
            return false;

        var data = new DataTransfer();
        data.Add(DataTransferItem.CreateText(text));

        await clipboard.SetDataAsync(data);
        await clipboard.FlushAsync();

        return true;
    }

    public async Task<string?> PasteAsync(CellKey targetCell)
    {
        var clipboard = Get();
        if (clipboard == null)
            return null;

        var clipboardText = await clipboard.TryGetTextAsync();
        if (string.IsNullOrEmpty(clipboardText))
            return null;

        bool isInternal = clipboardText == RawInput;
        if (!isInternal)
        {
            return PasteExternalContent(clipboardText);
        }

        CellKey sourceCell = SourceCell;

        if (Operation == ClipboardOperation.Cut)
        {
            if (sourceCell.Equals(targetCell))
            {
                CancelPendingCut();
                return null;
            }

            _workbookStore.MoveCell(sourceCell, targetCell);
            await ClearAsync();

            return clipboardText;
        }

        PasteInternal(targetCell);

        return clipboardText;
    }

    public void PasteInternal(CellKey targetCell)
    {
        CellKey sourceCell = SourceCell;
        _workbookStore.PasteCell(sourceCell, targetCell);
    }

    private string PasteExternalContent(string rawInput)
    {
        string pastedInput = rawInput
            .Replace("\r\n", " ")
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Replace("\t", " ");

        CancelPendingCut();

        return pastedInput;
    }

    public async Task CutCellAsync(CellKey sourceCell)
    {
        CancelPendingCut();

        string rawInput = _workbookStore.GetRawCellText(sourceCell);

        if (string.IsNullOrEmpty(rawInput))
            return;

        CellStyle? style = _workbookStore.GetCellStyle(sourceCell);

        if (await SetClipboardTextAsync(rawInput))
        {
            RawInput = rawInput;
            Style = style;
            SourceCell = sourceCell;
            Operation = ClipboardOperation.Cut;

            PendingCutChanged?.Invoke(this, sourceCell);
        }
    }

    public bool CancelPendingCut()
    {
        if (PendingCutCellKey is not CellKey cutCell)
            return false;

        ClearInternal();

        return true;
    }

    private void ClearInternal()
    {
        CellKey? previousCutCell = PendingCutCellKey;

        RawInput = string.Empty;
        Style = null;
        SourceCell = new CellKey(0, 1);
        Operation = ClipboardOperation.Copy;

        if (previousCutCell is CellKey cutCell)
            PendingCutChanged?.Invoke(this, cutCell);
    }

    public async Task ClearAsync()
    {
        var clipboard = Get();
        if (clipboard != null)
            await clipboard.ClearAsync();

        ClearInternal();
    }
}
