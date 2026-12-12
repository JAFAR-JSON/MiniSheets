namespace MiniSheets.Core.Model;

public struct AppWindow(int width = 1200, int height = 800, bool maximized = false)
{
    public int  Width     = width;
    public int  Height    = height;
    public bool Maximized = maximized;
}
