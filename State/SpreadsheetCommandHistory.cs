namespace MiniSheets.State;

public class SpreadsheetCommandHistory
{
    private readonly List<SpreadsheetCommand> _commands = new();
    private int _positionInHistory = -1;

    public SpreadsheetEvent Do(SpreadsheetCommand command)
    {
        ++_positionInHistory;

        if (_positionInHistory < _commands.Count)
        {
            _commands.RemoveRange(_positionInHistory, _commands.Count - _positionInHistory);
        }

        _commands.Add(command);
        return command.Execute();
    }

    public SpreadsheetEvent Undo()
    {
        if (_positionInHistory < 0)
        {
            throw new IndexOutOfRangeException();
        }

        SpreadsheetCommand command = _commands[_positionInHistory];
        _commands.RemoveAt(_positionInHistory--);
        return command.Unexecute();
    }

    public SpreadsheetEvent Redo()
    {
        if (_positionInHistory + 1 >= _commands.Count)
        {
            throw new IndexOutOfRangeException();
        }

        return _commands[++_positionInHistory].Execute();
    }
}
