using System.Diagnostics;
using MiniSheets.Core.Model;
using MiniSheets.Core.Format;

namespace MiniSheets.Core.Formula;

/// <summary>
/// This class is responsible for parsing formulas and value cells.
/// It does so by delegating the task to FormulaParser and ValueParser.
/// NOTE: This differs from the specification,
/// this components was added to manage both the existing.
/// The Parser that is responsible for parsing formulas is called the FormulaParser now.
/// </summary>
public class Parser
{
    private readonly FormulaParser _formulaParser;
    private readonly ValueParser   _valueParser  ;
    private readonly StyleManager  _styleManager ;

    public Parser(FormulaParser formulaParser, ValueParser valueParser, StyleManager styleManager)
    {
        _formulaParser = formulaParser;
        _valueParser   = valueParser  ;
        _styleManager  = styleManager ;
    }

    public AstNode Parse(Cell cell)
    {
        string text = cell.Raw;
        CellFormat format = _styleManager.GetStyle(cell.StyleId).Format;

        if (string.IsNullOrEmpty(text))
        {
            return new AstNode.Literal(new CellValue.Empty());
        }

        if (text.Length >= 1 && text[0] == '\'')
        {
            return new AstNode.Literal(new CellValue.Text(text.Substring(1)));
        }
        else if (text.Length >= 1 && text[0] == '=')
        {
            return format is CellFormat.Text
                ? new AstNode.Literal(new CellValue.Text(text))
                : _formulaParser.ParseFormula(text);
        }

        return format switch
        {
            CellFormat.General => _valueParser.AttemptParseBoolean(cell)
                ?? _valueParser.AttemptParseNumber(cell)
                ?? _valueParser.AttemptParseCurrency(cell)
                ?? _valueParser.AttemptParseDate(cell)
                ?? new AstNode.Literal(new CellValue.Text(text)),

            CellFormat.Text => new AstNode.Literal(new CellValue.Text(text)),

            CellFormat.Number   => _valueParser.AttemptParseNumber  (cell) ?? ReturnError(),
            CellFormat.Currency => _valueParser.AttemptParseCurrency(cell) ?? ReturnError(),
            CellFormat.Date     => _valueParser.AttemptParseDate    (cell) ?? ReturnError(),
            _ => ReturnError()
        };
    }

    private AstNode ReturnError()
        => new AstNode.Literal(new CellValue.Error.Value());
}
