using MiniSheets.Core.Model;
using MiniSheets.Shared;

namespace MiniSheets.Core.Formula;

public class ReferenceRewriter
{
    public AstNode MoveReferences(AstNode ast, int columnsRight, int rowsDown)
        => ast switch
        {
            AstNode.Primary.Cell n => MoveReferencesCell(n, columnsRight, rowsDown),
            AstNode.Primary.Range n => n,

            AstNode.Call n => n with
                { Arguments = n.Arguments.Select
                    (arg => MoveReferences(arg, columnsRight, rowsDown)).ToArray() },

            AstNode.Unary n => n with
                { Body = MoveReferences(n.Body, columnsRight, rowsDown) },

            AstNode.Binary n => n with
                {
                    Left  = MoveReferences(n.Left , columnsRight, rowsDown),
                    Right = MoveReferences(n.Right, columnsRight, rowsDown),
                },

            {} n => n,
        };

    public AstNode MoveReferencesCell(AstNode.Primary.Cell n, int columnsRight, int rowsDown)
    {
        int newColumn = n.Column + columnsRight;
        int newRow = n.Row + rowsDown;

        return (newColumn < ColumnEncodingConverter.Decode("A")
                || ColumnEncodingConverter.Decode("ZZ") < newColumn
                || newRow < 1
                || 10000 < newRow)
            ? new AstNode.Primary.Error("#REF!")
            : n with { Column = newColumn, Row = newRow, };
    }

    public AstNode MoveReferencesRange(AstNode.Primary.Range n, int columnsRight, int rowsDown)
        => MoveReferencesCell(n.Start, columnsRight, rowsDown) switch
        {
            AstNode.Primary.Cell startCell =>
                MoveReferencesCell(n.Start, columnsRight, rowsDown) switch
                {
                    AstNode.Primary.Cell endCell =>
                        n with { Start = startCell, End = endCell },

                    { } endCell => endCell
                },

            { } startCell => startCell
        };
        
    public AstNode ReplaceReferences(AstNode ast, int oldColumn, int oldRow, int newColumn, int newRow)
    {
        return ast switch
        {
            AstNode.Primary.Cell cell =>
                ReplaceCellReference(cell, oldColumn, oldRow, newColumn, newRow),

            AstNode.Primary.Range range => range with
            {
                Start = ReplaceCellReference(range.Start, oldColumn, oldRow, newColumn, newRow),
                End = ReplaceCellReference(range.End, oldColumn, oldRow, newColumn, newRow)
            },

            AstNode.Call call => call with
            {
                Arguments = call.Arguments
                    .Select(arg => ReplaceReferences(arg, oldColumn, oldRow, newColumn, newRow))
                    .ToArray()
            },

            AstNode.Unary unary => unary with
            {
                Body = ReplaceReferences(unary.Body, oldColumn, oldRow, newColumn, newRow)
            },

            AstNode.Binary binary => binary with
            {
                Left = ReplaceReferences(binary.Left, oldColumn, oldRow, newColumn, newRow),
                Right = ReplaceReferences(binary.Right, oldColumn, oldRow, newColumn, newRow)
            },

            _ => ast
        };
    }

    private static AstNode.Primary.Cell ReplaceCellReference(AstNode.Primary.Cell cell, int oldColumn, int oldRow, int newColumn, int newRow)
    {
        if (cell.Column != oldColumn || cell.Row != oldRow)
            return cell;

        return cell with
        {
            Column = newColumn,
            Row = newRow
        };
    }

    public string ToRawInput(AstNode ast)
    {
        return ast switch
        {
            AstNode.Literal literal => LiteralToRawInput(literal.Value),
            AstNode.Primary.Cell cell => CellToRawInput(cell),
            AstNode.Primary.Range range =>
                $"{ToRawInput(range.Start)}:{ToRawInput(range.End)}",
            AstNode.Primary.Text text =>
                $"\"{text.Value}\"",
            AstNode.Primary.Date date =>
                date.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            AstNode.Primary.Number number => number.Value,
            AstNode.Primary.Error error => error.Value,
            AstNode.Call call =>
                $"{call.Name}({string.Join(", ", call.Arguments.Select(ToRawInput))})",
            AstNode.Unary unary => UnaryToRawInput(unary),
            AstNode.Binary binary =>
                $"({ToRawInput(binary.Left)} {BinaryOperatorToRawInput(binary.Op)} {ToRawInput(binary.Right)})",
            _ => throw new InvalidOperationException($"Unsupported AST node type: {ast.GetType().Name}")
        };
    }

    private static string CellToRawInput(AstNode.Primary.Cell cell)
    {
        string column = ColumnEncodingConverter.Encode(cell.Column)
            ?? throw new InvalidOperationException($"Invalid column index: {cell.Column}");
        return $"{(cell.isColumnFixed ? "$" : "")}{column}{(cell.isRowFixed ? "$" : "")}{cell.Row}";
    }

    private static string LiteralToRawInput(CellValue value)
        => value switch
        {
            CellValue.Empty => "\"\"",
            CellValue.Number number => number.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
            CellValue.Decimal number => number.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
            CellValue.Text text => $"\"{text.Value}\"",
            CellValue.Bool boolean => boolean.Value ? "TRUE" : "FALSE",
            CellValue.Date date => date.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            CellValue.Error error => error.Value,
            _ => throw new InvalidOperationException($"Unsupported cell value type: {value.GetType().Name}")
        };

    private static string UnaryOperatorToRawInput(UnaryAstNodeOperator op)
        => op switch
        {
            UnaryAstNodeOperator.Negate => "-",
            UnaryAstNodeOperator.Plus => "+",
            UnaryAstNodeOperator.Percentify =>
                throw new InvalidOperationException("Percent operators require their body."),
            _ => throw new InvalidOperationException($"Unsupported unary operator: {op}")
        };

    private string UnaryToRawInput(AstNode.Unary unary)
        => unary.Op is UnaryAstNodeOperator.Percentify
            ? $"({ToRawInput(unary.Body)})%"
            : $"{UnaryOperatorToRawInput(unary.Op)}({ToRawInput(unary.Body)})";

    private static string BinaryOperatorToRawInput(BinaryAstNodeOperator op)
        => op switch
        {
            BinaryAstNodeOperator.Add => "+",
            BinaryAstNodeOperator.Subtract => "-",
            BinaryAstNodeOperator.Multiply => "*",
            BinaryAstNodeOperator.Divide => "/",
            BinaryAstNodeOperator.Join => "&",
            BinaryAstNodeOperator.Equal => "=",
            BinaryAstNodeOperator.NotEqual => "<>",
            BinaryAstNodeOperator.LessThan => "<",
            BinaryAstNodeOperator.GreaterThan => ">",
            BinaryAstNodeOperator.LessThanEqual => "<=",
            BinaryAstNodeOperator.GreaterThanEqual => ">=",
            BinaryAstNodeOperator.Raise => "^",
            _ => throw new InvalidOperationException($"Unsupported binary operator: {op}")
        };
}
