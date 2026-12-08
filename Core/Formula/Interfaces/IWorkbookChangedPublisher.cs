using MiniSheets.Core.Model;

namespace MiniSheets.Core.Formula;

public interface IWorkbookChangedPublisher
{
    public void AddSubscriber    (IWorkbookChangedSubscriber subscriber);
    public void RemoveSubscriber (IWorkbookChangedSubscriber subscriber);

    /// <summary>
    /// This function also is responsible for notifying all subsribers.
    /// </summary>
    public void SetWorkbook(Workbook workbook);
}
