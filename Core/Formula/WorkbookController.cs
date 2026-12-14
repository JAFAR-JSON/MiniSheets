using MiniSheets.Core.Model;

namespace MiniSheets.Core.Formula;

/// <summary>
/// Is responsible for returning the current workbook stored within it.
/// Is the publisher in the subscriber/publisher pattern.
/// There are two reasons this class is needed.
/// <list type="bullet">
///     <item>
///         Not having it, would require adding seperate SetWorkbook()
///         functions to a bunch of components.
///     </item>
///     <item>
///         Makes it really easy to mark certain components
///         (i.e. those that separately hold workbook related information outside of the workbook,
///         such as the Recalculator) as dirty, and force them to carry out some kind operation.
///     </item>
/// </list>
/// </summary>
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
