using MiniSheets.Core.Model;

namespace MiniSheets.IO;

public class CsvSerializer
{
    private const int maxCellLength = 32767;
    private const int maxRowCount = 10000;
    private const int maxColumnCount = 702;
    
    public Workbook Deserialize(List<List<string>> csvContent)
    {
        var workbook = new Workbook();
        Sheet sheet = new Sheet();
        int rowCount = Math.Min(csvContent.Count, maxRowCount);
        for (int row = 0; row < rowCount; row++)
        {
            var columnCount = Math.Min(csvContent[row].Count, maxColumnCount);
            for (int col = 0; col < columnCount; col++)
            {
                var cellKey = new CellKey(col, row + 1);
                var value = csvContent[row][col];
                if (value.Length > maxCellLength)
                {
                    value = value.Substring(0, maxCellLength);
                }
                var cell = new Cell { };
                cell.Raw = value;
                sheet.Cells.Add(cellKey, cell);
            }
        }
        workbook.Sheet = sheet;
        return workbook;
    }
}
