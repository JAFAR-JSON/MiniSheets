using MiniSheets.Shared;
using MiniSheets.Core.Model;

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
            ? new AstNode.Primary.Error.Ref()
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

                {} endCell => endCell
            },

            {} startCell => startCell
        };
}
