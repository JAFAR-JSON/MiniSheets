namespace MiniSheets.State;

/// <summary>
/// Implements the Command design pattern for undo/redo behaviour.
/// Responsible for executing the functions associated with individual SpreadsheetCommands,
/// and storing them.
/// </summary>
public class SpreadsheetCommandHistory
{
    private readonly List<SpreadsheetCommand> _commands = new();
    private int _positionInHistory = -1;
    private const int _maxHistorySize = 100;

    public bool CanUndo => _positionInHistory >= 0;
    public bool CanRedo => _positionInHistory + 1 < _commands.Count;

    public SpreadsheetEvent Do(SpreadsheetCommand command)
    {
        ++_positionInHistory;

        if (_positionInHistory < _commands.Count)
        {
            _commands.RemoveRange(_positionInHistory, _commands.Count - _positionInHistory);
        }
        else if (_commands.Count >= _maxHistorySize)
        {
            _commands.RemoveAt(0);
            --_positionInHistory;
        }

        _commands.Add(command);
        return command.Execute();
    }

    public SpreadsheetEvent? Undo()
    {
        if (_positionInHistory < 0)
        {
            return null;
        }

        return _commands[_positionInHistory--].Unexecute();
    }

    public SpreadsheetEvent? Redo()
    {
        if (_positionInHistory + 1 >= _commands.Count)
        {
            return null;
        }

        return _commands[++_positionInHistory].Execute();
    }

    public void DeleteHistory()
    {
        _commands.Clear();
        _positionInHistory = -1;
    }
}
