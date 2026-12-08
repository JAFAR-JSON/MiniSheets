namespace MiniSheets.State;

public interface ISpreadsheetEventSubscriber
{
    public void Update(SpreadsheetEvent spreadsheetEvent);
}
