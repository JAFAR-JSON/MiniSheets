namespace MiniSheets.State;

public class SpreadsheetCommandHistory
{
    private readonly List<SpreadsheetCommand> _commands = new();
    private int _positionInHistory = -1;
    private const int MaxHistorySize = 100;

    public SpreadsheetEvent Do(SpreadsheetCommand command)
    {
        ++_positionInHistory;

        if (_positionInHistory < _commands.Count)
        {
            _commands.RemoveRange(_positionInHistory, _commands.Count - _positionInHistory);
        }
        else if (_commands.Count >= MaxHistorySize)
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

        SpreadsheetCommand command = _commands[_positionInHistory];
        //_commands.RemoveAt(_positionInHistory--);
        _positionInHistory--;
        return command.Unexecute();
    }

    public SpreadsheetEvent? Redo()
    {
        if (_positionInHistory + 1 >= _commands.Count)
        {
            return null;
        }

        return _commands[++_positionInHistory].Execute();
    }
}
