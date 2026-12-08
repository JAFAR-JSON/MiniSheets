namespace MiniSheets.State;

public abstract class SpreadsheetCommand
{
    private bool _hasBeenExecuted = false;

    public void Execute()
    {
        if (_hasBeenExecuted)
            throw new InvalidOperationException
                ("Cannot execute a command that has been executed.");

        _hasBeenExecuted = true;
        ExecuteInner();
    }

    public void Unexecute()
    {
        if (!_hasBeenExecuted)
            throw new InvalidOperationException
                ("Cannot unexecute a command that hasn't been executed.");

        _hasBeenExecuted = false;
        UnexecuteInner();
    }

    protected abstract void ExecuteInner();
    protected abstract void UnexecuteInner();
}
