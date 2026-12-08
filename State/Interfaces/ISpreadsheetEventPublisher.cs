namespace MiniSheets.State;

public interface ISpreadsheetEventPublisher
{
    public void AddSubscriber    (ISpreadsheetEventSubscriber subscriber);
    public void RemoveSubscriber (ISpreadsheetEventSubscriber subscriber);
    public void NotifySubscribers(SpreadsheetEvent spreadsheetEvent);
}
