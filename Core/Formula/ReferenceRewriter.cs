using MiniSheets.Shared;
using MiniSheets.Core.Model;
using System.Diagnostics;

namespace MiniSheets.Core.Formula;

public class ReferenceRewriter
{
    private readonly Queue<AstNode.Primary.Cell> _cellsToChangeQueue = new();

    public string? MoveReferences(Cell cell, int columnsRight, int rowsDown)
    {
        if (cell.Ast is not AstNode cellAst)
            throw new UnreachableException("Ast cannot be null");

        _cellsToChangeQueue.Clear();

        try
        {
            MoveReferencesInAst(cellAst, columnsRight, rowsDown);
        }
        catch (ArgumentException) { return null; }

        string result = cell.Raw;
        foreach (AstNode.Primary.Cell changed
                in _cellsToChangeQueue.OrderByDescending(x => x.Info.Start))
        {
            var info = changed.Info;

            string replacementText = FormatCellReference(changed);

            result = result.Remove(info.Start, info.Length)
                .Insert(info.Start, replacementText);
        }

        return result;
    }

    public void MoveReferencesInAst(AstNode ast, int columnsRight, int rowsDown)
    {
        switch (ast)
        {
            case AstNode.Primary.Cell cell:
                MoveReferencesCellInAst(cell, columnsRight, rowsDown);
                break;

            case AstNode.Primary.Range range:
                MoveReferencesRangeInAst(range, columnsRight, rowsDown);
                break;

            case AstNode.Call call:
                foreach (var arg in call.Arguments)
                {
                    MoveReferencesInAst(arg, columnsRight, rowsDown);
                }
                break;

            case AstNode.Unary unary:
                MoveReferencesInAst(unary.Body, columnsRight, rowsDown);
                break;

            case AstNode.Binary n:
                MoveReferencesInAst(n.Left , columnsRight, rowsDown);
                MoveReferencesInAst(n.Right, columnsRight, rowsDown);
                break;
        }
    }

    // public AstNode MoveReferencesCellInAst(AstNode.Primary.Cell n, int columnsRight, int rowsDown)
    // {
    //     int newColumn = n.Column + columnsRight;
    //     int newRow = n.Row + rowsDown;
    //
    //     return (newColumn < ColumnEncodingConverter.Decode("A")
    //             || ColumnEncodingConverter.Decode("ZZ") < newColumn
    //             || newRow < 1
    //             || 10000 < newRow)
    //         ? new AstNode.Primary.Error.Ref()
    //         : n with { Column = newColumn, Row = newRow, };
    // }
    public void MoveReferencesCellInAst(AstNode.Primary.Cell cell, int columnsRight, int rowsDown)
    {
        int newColumn = cell.isColumnFixed
            ? cell.Column
            : cell.Column + columnsRight;

        int newRow = cell.isRowFixed
            ? cell.Row
            : cell.Row + rowsDown;

        var newCell = cell with
        {
            Column = newColumn,
            Row = newRow,
        };

        if (newColumn < ColumnEncodingConverter.Decode("A")
                || ColumnEncodingConverter.Decode("ZZ") < newColumn
                || newRow < 1
                || 10000 < newRow)
            throw new ArgumentException("Cannot move references.");

        _cellsToChangeQueue.Enqueue(newCell);
    }

    public void MoveReferencesRangeInAst(AstNode.Primary.Range range, int columnsRight, int rowsDown)
    {
        MoveReferencesCellInAst(range.Start, columnsRight, rowsDown);
        MoveReferencesCellInAst(range.End  , columnsRight, rowsDown);
    }

    public string? ReplaceReferences(Cell cell, CellKey oldKey, CellKey newKey)
    {
        if (cell.Ast is not AstNode cellAst)
            throw new UnreachableException("Ast cannot be null");

        _cellsToChangeQueue.Clear();

        ReplaceReferencesInAst(cellAst, oldKey, newKey);

        string result = cell.Raw;
        foreach (AstNode.Primary.Cell changed
                in _cellsToChangeQueue.OrderByDescending(x => x.Info.Start))
        {
            var info = changed.Info;

            string replacementText = FormatCellReference(changed);

            result = result.Remove(info.Start, info.Length)
                .Insert(info.Start, replacementText);
        }

        return result;
    }

    // TODO: Think about how ranges and fixed cells are calculated.
    private void ReplaceReferencesInAst(AstNode ast, CellKey oldKey, CellKey newKey)
    {
        switch (ast)
        {
            case AstNode.Primary.Cell cell:
                ReplaceCellReferenceInAst(cell, oldKey, newKey);
                break;

            // AstNode.Primary.Range range => range with
            // {
            //     Start = ReplaceCellReferenceInAst(range.Start, oldKey, newKey),
            //     End = ReplaceCellReferenceInAst(range.End, oldKey, newKey)
            // },
            case AstNode.Primary.Range range:
                ReplaceCellReferenceInAst(range.Start, oldKey, newKey);
                ReplaceCellReferenceInAst(range.End, oldKey, newKey);
                break;

            case AstNode.Call call:
                foreach (var arg in call.Arguments)
                {
                    ReplaceReferencesInAst(arg, oldKey, newKey);
                }
                break;

            case AstNode.Unary unary:
                ReplaceReferencesInAst(unary.Body, oldKey, newKey);
                break;

            case AstNode.Binary binary:
                ReplaceReferencesInAst(binary.Left , oldKey, newKey);
                ReplaceReferencesInAst(binary.Right, oldKey, newKey);
                break;
        }
    }

    private void ReplaceCellReferenceInAst(AstNode.Primary.Cell cell, CellKey oldKey, CellKey newKey)
    {
        if (cell.Column != oldKey.Column || cell.Row != oldKey.Row)
            return;

        AstNode.Primary.Cell newCell = cell with
        {
            Column = newKey.Column,
            Row = newKey.Row
        };

        _cellsToChangeQueue.Enqueue(newCell);
    }

    private string FormatCellReference(AstNode.Primary.Cell astCell)
        => (astCell.isColumnFixed ? "$" : "")
        + ColumnEncodingConverter.Encode(astCell.Column)
        + (astCell.isRowFixed ? "$" : "")
        + astCell.Row.ToString();
}
