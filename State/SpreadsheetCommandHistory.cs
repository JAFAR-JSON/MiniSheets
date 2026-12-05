namespace MiniSheets.State;

public class SpreadsheetCommandHistory
{
    private readonly List<ISpreadsheetCommand> _commands = new();
    private int _positionInHistory = -1;

    public void Do(ISpreadsheetCommand command)
    {
        command.Execute();
        ++_positionInHistory;

        if (_positionInHistory < _commands.Count)
        {
            _commands.RemoveRange(_positionInHistory, _commands.Count - _positionInHistory);
        }

        _commands.Add(command);
    }

    public void Undo()
    {
        if (_positionInHistory < 0)
        {
            throw new IndexOutOfRangeException();
        }

        _commands[_positionInHistory].Unexecute();
        _commands.RemoveAt(_positionInHistory--);
    }

    public void Redo()
    {
        if (_positionInHistory + 1 >= _commands.Count)
        {
            throw new IndexOutOfRangeException();
        }

        _commands[++_positionInHistory].Execute();
    }
}
