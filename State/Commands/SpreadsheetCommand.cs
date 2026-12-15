namespace MiniSheets.State;

/// <summary>
/// Parent class to all SpreadsheetCommands.
/// </summary>
public abstract class SpreadsheetCommand
{
    private bool _hasBeenExecuted = false;

    public SpreadsheetEvent Execute()
    {
        if (_hasBeenExecuted)
            throw new InvalidOperationException
                ("Cannot execute a command that has been executed.");

        _hasBeenExecuted = true;
        return ExecuteInner();
    }

    public SpreadsheetEvent Unexecute()
    {
        if (!_hasBeenExecuted)
            throw new InvalidOperationException
                ("Cannot unexecute a command that hasn't been executed.");

        _hasBeenExecuted = false;
        return UnexecuteInner();
    }

    protected abstract SpreadsheetEvent ExecuteInner();
    protected abstract SpreadsheetEvent UnexecuteInner();
}
