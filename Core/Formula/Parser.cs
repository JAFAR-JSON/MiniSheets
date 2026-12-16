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

    public AstNode Parse(string raw, ref int styleId)
    {
        CellFormat format = _styleManager.GetStyle(styleId).Format;

        if (string.IsNullOrEmpty(raw))
        {
            return new AstNode.Literal(new CellValue.Empty());
        }

        if (raw.Length >= 1 && raw[0] == '\'')
        {
            return new AstNode.Literal(new CellValue.Text(raw.Substring(1)));
        }
        else if (raw.Length >= 1 && raw[0] == '=')
        {
            return format is CellFormat.Text
                ? new AstNode.Literal(new CellValue.Text(raw))
                : _formulaParser.ParseFormula(raw);
        }

        CellValue cellValue = format switch
        {
            CellFormat.General => _valueParser.AttemptParseBoolean(raw)
                ?? _valueParser.AttemptParseNumber(raw)
                ?? _valueParser.AttemptParseCurrency(raw, ref styleId)
                ?? _valueParser.AttemptParseDate(raw)
                ?? new CellValue.Text(raw),

            CellFormat.Text => new CellValue.Text(raw),

            CellFormat.Number   => _valueParser.AttemptParseNumber  (raw) ?? ReturnError(),
            CellFormat.Currency => _valueParser.AttemptParseCurrency(raw, ref styleId) ?? ReturnError(),
            CellFormat.Date     => _valueParser.AttemptParseDate    (raw) ?? ReturnError(),
            _ => ReturnError()
        };

        return new AstNode.Literal(cellValue);
    }

    private CellValue ReturnError()
        => new CellValue.Error.Value();
}
