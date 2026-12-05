namespace MiniSheets.State;

public interface ISpreadsheetCommand
{
    public void Execute();
    public void Unexecute();
}
