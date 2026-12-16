using Avalonia.Input;
using MiniSheets.UI.Models;

namespace MiniSheets.UI;

// Class that handles keyboard input in GridView
public sealed class KeyboardHandler
{
    private const int MaxRows = 10000;
    private const int MaxColumns = 702;

    public KeyboardAction GetAction(KeyEventArgs keyEvent, KeyboardContext context)
    {
        if (context == KeyboardContext.EnterMode)
        {
            if (keyEvent.Key == Key.Escape)
                return KeyboardAction.CancelEdit;

            return IsNavigationKey(keyEvent.Key)
                ? KeyboardAction.Navigate
                : KeyboardAction.None;
        }

        if (context == KeyboardContext.EditMode)
        {
            return keyEvent.Key switch
            {
                Key.Escape => KeyboardAction.CancelEdit,
                Key.Up or Key.Down => KeyboardAction.None,
                Key.Enter or Key.Tab => KeyboardAction.Navigate,
                _ => KeyboardAction.None
            };
        }

        if (keyEvent.Key == Key.Escape)
            return KeyboardAction.CancelPendingCut;

        if ((keyEvent.Key is Key.Delete or Key.Back) && !HasCommandModifier(keyEvent))
            return KeyboardAction.ClearContents;

        if (HasCommandModifier(keyEvent))
        {
            return keyEvent.Key switch
            {
                Key.Z => KeyboardAction.Undo,
                Key.Y => KeyboardAction.Redo,
                Key.C => KeyboardAction.Copy,
                Key.V => KeyboardAction.Paste,
                Key.X => KeyboardAction.Cut,
                Key.Home => KeyboardAction.Navigate,
                _ => KeyboardAction.None
            };
        }

        if (keyEvent.Key == Key.F2)
            return KeyboardAction.Edit;

        if (IsNavigationKey(keyEvent.Key))
            return KeyboardAction.Navigate;

        return IsInputKey(keyEvent)
            ? KeyboardAction.StartInput
            : KeyboardAction.None;
    }

    public bool TryGetNavigationTarget(
        int currentRow,
        int currentColumn,
        KeyEventArgs keyEvent,
        int pageSize,
        out int targetRow,
        out int targetColumn)
    {
        targetRow = currentRow;
        targetColumn = currentColumn;
        bool shiftPressed = (keyEvent.KeyModifiers & KeyModifiers.Shift) != 0;
        bool ctrlPressed = (keyEvent.KeyModifiers & KeyModifiers.Control) != 0;

        switch (keyEvent.Key)
        {
            case Key.Tab when !shiftPressed && currentColumn < MaxColumns:
                targetColumn++;
                break;
            case Key.Tab when shiftPressed && currentColumn > 1:
                targetColumn--;
                break;
            case Key.Left when currentColumn > 1:
                targetColumn--;
                break;
            case Key.Right when currentColumn < MaxColumns:
                targetColumn++;
                break;
            case Key.Up when currentRow > 0:
                targetRow--;
                break;
            case Key.Down when currentRow < MaxRows - 1:
                targetRow++;
                break;
            case Key.Enter when !shiftPressed && currentRow < MaxRows - 1:
                targetRow++;
                break;
            case Key.Enter when shiftPressed && currentRow > 0:
                targetRow--;
                break;
            case Key.PageUp when currentRow > 0:
                targetRow = Math.Max(0, currentRow - pageSize);
                break;
            case Key.PageDown when currentRow < MaxRows - 1:
                targetRow = Math.Min(MaxRows - 1, currentRow + pageSize);
                break;
            case Key.Home when ctrlPressed:
                targetRow = 0;
                targetColumn = 1;
                break;
            case Key.Home when !ctrlPressed:
                targetColumn = 1;
                break;
            default:
                return false;
        }

        return true;
    }

    // Used for getting file actions
    public KeyboardAction GetApplicationAction(KeyEventArgs keyEvent)
    {
        if (!HasCommandModifier(keyEvent))
            return KeyboardAction.None;

        return keyEvent.Key switch
        {
            Key.N => KeyboardAction.NewWorkbook,
            Key.O => KeyboardAction.OpenWorkbook,

            Key.S when keyEvent.KeyModifiers.HasFlag(KeyModifiers.Shift)
                => KeyboardAction.SaveWorkbookAs,

            Key.S => KeyboardAction.SaveWorkbook,

            _ => KeyboardAction.None
        };
    }

    private static bool IsNavigationKey(Key key)
        => key is Key.Enter or Key.Left or Key.Right or Key.Up or Key.Down or Key.Tab or Key.PageUp or Key.PageDown or Key.Home;

    private static bool IsInputKey(KeyEventArgs keyEvent)
    {
        if ((keyEvent.KeyModifiers &
             (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
            return false;

        return !string.IsNullOrEmpty(keyEvent.KeySymbol);
    }

    private static bool HasCommandModifier(KeyEventArgs keyEvent)
        => (keyEvent.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
}


