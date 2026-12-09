using System.Diagnostics;
using MiniSheets.Core.Model;

namespace MiniSheets.Core.Formula;

public class StyleManager
{
    private readonly WorkbookController _workbookController;
    private Workbook _workbook => _workbookController.GetWorkbook();
    
    public StyleManager(WorkbookController workbookController)
    {
        _workbookController = workbookController;
    }

    public CellStyle GetStyle(int styleIndex)
    {
        var Styles = _workbook.Styles;
        if (Styles.TryGetValue(styleIndex, out CellStyle? styleOrNull))
        {
            if (styleOrNull is not CellStyle style)
            {
                return new CellStyle();
            }

            return style;
        }

        return new CellStyle();
    }

    public bool SetStyle(int styleIndex, CellStyle style)
    {
        if (styleIndex == 0) return false;
        if (_workbook.Styles.ContainsKey(styleIndex)) return false;

        _workbook.Styles[styleIndex] = style;

        return true;
    }

    public int AddStyle(CellStyle style)
    {
        for (int i = 1; true; ++i)
        {
            if (!_workbook.Styles.ContainsKey(i))
            {
                _workbook.Styles[i] = style;
                return i;
            }
        }

        throw new UnreachableException();
    }

    public int? FindStyle(CellStyle style)
    {
        foreach (var kvp in _workbook.Styles)
        {
            if (style.Equals(kvp.Value))
            {
                return kvp.Key;
            }
        }

        return null;
    }
}
