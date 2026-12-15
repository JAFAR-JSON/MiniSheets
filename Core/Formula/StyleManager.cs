using System.Diagnostics;
using MiniSheets.Core.Model;

namespace MiniSheets.Core.Formula;

/// <summary>
/// Exposed APIs for manipulation of styles, as they are defined in the Workbook.
/// </summary>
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
        ApplyStyleConstraints(ref style);

        if (styleIndex == 0) return false;
        if (_workbook.Styles.ContainsKey(styleIndex)) return false;

        _workbook.Styles[styleIndex] = style;

        return true;
    }

    public int SetStyle(CellStyle style)
        => FindStyle(style) is int foundStyleId
            ? foundStyleId
            : AddStyle(style);

    public int AddStyle(CellStyle style)
    {
        ApplyStyleConstraints(ref style);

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

    /// <summary>
    /// Constraints on formats "Number" and "Currency" as defined in section 3.4.1
    /// </summary>
    private void ApplyStyleConstraints(ref CellStyle style)
    {
        switch (style.Format)
        {
            case CellFormat.Number:
                if (style.Decimals < 0)
                    style = style with { Decimals =  0 };
                else if (style.Decimals > 10)
                    style = style with { Decimals = 10 };
                break;

            case CellFormat.Currency:
                if (style.Decimals < 0)
                    style = style with { Decimals = 0 };
                else if (style.Decimals > 4)
                    style = style with { Decimals = 4 };
                break;
        }
    }
}
