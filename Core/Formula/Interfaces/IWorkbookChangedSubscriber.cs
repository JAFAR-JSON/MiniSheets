namespace MiniSheets.Core.Formula;

/// <summary>
/// Is the subscriber in the subscriber/publisher pattern.
/// </summary>
public interface IWorkbookChangedSubscriber
{
    public void Update();
}
