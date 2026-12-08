using MiniSheets.Core.Model;

namespace MiniSheets.Core.Formula;

public class WorkbookController : IWorkbookChangedPublisher
{
    private Workbook _workbook;
    private readonly List<IWorkbookChangedSubscriber> _subscribers = new();

    public WorkbookController(Workbook workbook)
    {
        _workbook = workbook;
    }

    public void AddSubscriber(IWorkbookChangedSubscriber subscriber)
    {
        _subscribers.Add(subscriber);
    }

    public void RemoveSubscriber(IWorkbookChangedSubscriber subscriber)
    {
        if (!_subscribers.Remove(subscriber))
        {
            throw new ArgumentException("No such subscriber exists.");
        }
    }

    public void SetWorkbook(Workbook workbook)
    {
        _workbook = workbook;
        foreach (var subscriber in _subscribers)
        {
            subscriber.Update();
        }
    }

    public Workbook GetWorkbook()
        => _workbook;
}
