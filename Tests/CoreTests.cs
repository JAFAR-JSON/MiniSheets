using Xunit.Abstractions;
using MiniSheets.Core.Formula;
using MiniSheets.Core.Format;
using MiniSheets.Core.Model;

namespace MiniSheets.Tests;

// public class CoreTests
// {
//     private readonly ITestOutputHelper _output;
//
//     public CoreTests(ITestOutputHelper output)
//     {
//         _output = output;
//     }
//
//     private static SpreadsheetEngine CreateSpreadsheetEngine(Workbook workbook)
//         => new SpreadsheetEngine(workbook, new LocaleSettings());
//
//     [Fact]
//     public void SpreadsheetEngine_EmptyWorkbook_NoExceptions()
//     {
//         Workbook workbook = new();
//
//         try
//         {
//             CreateSpreadsheetEngine(workbook);
//         }
//         catch (Exception e)
//         {
//             Assert.Fail(e.ToString());
//         }
//     }
//
//     [Fact]
//     public void SpreadsheetEngine_SetSimpleArithmeticExpression_ReturnsFive()
//     {
//         Workbook workbook = new();
//
//         try
//         {
//             SpreadsheetEngine spreadsheetEngine = CreateSpreadsheetEngine(workbook);
//
//             spreadsheetEngine.SetCellText(new CellKey(0, 1), "2");
//             spreadsheetEngine.SetCellText(new CellKey(0, 2), "3");
//             spreadsheetEngine.SetCellText(new CellKey(0, 3), "=A1+A2");
//
//             Cell cell = workbook.GetCell(new CellKey(0, 3));
//             Assert.True(cell.Value is CellValue.Number, "Cell value is not a number: " + cell.Value);
//             if (cell.Value is CellValue.Number number)
//             {
//                 Assert.True(number.Value == 5, "number.Value == " + number.Value.ToString());
//             }
//         }
//         catch (Exception e)
//         {
//             Assert.Fail(e.ToString());
//         }
//     }
//
//     [Fact]
//     public void SpreadsheetEngine_GetRawAndFormattedCellText_ReturnsDifferentRepresentations()
//     {
//         Workbook workbook = new();
//         SpreadsheetEngine spreadsheetEngine = CreateSpreadsheetEngine(workbook);
//         CellKey cellKey = new(0, 1);
//
//         spreadsheetEngine.SetCellText(cellKey, "=1+2");
//
//         Assert.Equal("=1+2", spreadsheetEngine.GetRawCellText(cellKey));
//         Assert.Equal("3", spreadsheetEngine.GetFormattedCellText(cellKey));
//     }
//
//     [Fact]
//     public void SpreadsheetEngine_SetJoinText_ReturnsJoined()
//     {
//         Workbook workbook = new();
//
//         try
//         {
//             SpreadsheetEngine spreadsheetEngine = CreateSpreadsheetEngine(workbook);
//
//             spreadsheetEngine.SetCellText(new CellKey(0, 1), "Hello");
//             spreadsheetEngine.SetCellText(new CellKey(0, 2), ", World!");
//             spreadsheetEngine.SetCellText(new CellKey(0, 3), "=A1&A2");
//
//             Cell cell = workbook.GetCell(new CellKey(0, 3));
//             Assert.True(cell.Value is CellValue.Text, "Cell value is not a number: " + cell.Value);
//             if (cell.Value is CellValue.Text text)
//             {
//                 Assert.True(text.Value.Equals("Hello, World!"), "text.Value == " + text.Value);
//             }
//         }
//         catch (Exception e)
//         {
//             Assert.Fail(e.ToString());
//         }
//     }
//
//     [Fact]
//     public void SpreadsheetEngine_SumRangeAndArgument_Returns10()
//     {
//         Workbook workbook = new();
//
//         try
//         {
//             SpreadsheetEngine spreadsheetEngine = CreateSpreadsheetEngine(workbook);
//
//             // Console.WriteLine($"DEBUG: CoreTests: {true}");
//             spreadsheetEngine.SetCellText(new CellKey(0, 1), "1");
//             spreadsheetEngine.SetCellText(new CellKey(0, 2), "2");
//             spreadsheetEngine.SetCellText(new CellKey(0, 3), "7");
//             spreadsheetEngine.SetCellText(new CellKey(1, 1), "7");
//             spreadsheetEngine.SetCellText(new CellKey(0, 4), "=SUM(A1:A3, B1)");
//             // Console.WriteLine($"DEBUG: CoreTests: {cellKeys.Count}");
//
//             Cell cell = workbook.GetCell(new CellKey(0, 4));
//             // Console.WriteLine($"DEBUG: CoreTests: {cell.Ast}");
//             if (cell.Ast is AstNode.Call nodeCall)
//             {
//                 // Console.WriteLine($"DEBUG: CoreTests: {nodeCall.Arguments.Length}");
//                 // Console.WriteLine($"DEBUG: CoreTests: {nodeCall.Arguments[0]}");
//             }
//             Assert.True(cell.Value is CellValue.Number, "Cell value is not a number: " + cell.Value);
//             if (cell.Value is CellValue.Number number)
//             {
//                 Assert.True(number.Value == 17, "text.Value == " + number);
//             }
//         }
//         catch (Exception e)
//         {
//             Assert.Fail(e.ToString());
//         }
//     }
// }
