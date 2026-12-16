using MiniSheets.Core.Model;
using MiniSheets.Shared;
using System.Diagnostics;

namespace MiniSheets.Core.Formula;

/// <summary>
/// Responsible for rewriting references (for stuff like moving or pasting cells).
/// This is done by taking a cell and then returning a string with the applied transformations.
/// </summary>
public class ReferenceRewriter
{
    private readonly Queue<AstNode.Primary.Cell> _cellsToChangeQueue = new();

    /// <summary>
    /// Takes a cell, and returns it's raw input,
    /// with the columns and rows moved by the degree specified in the function arguments.
    /// <summary>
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

    private void MoveReferencesInAst(AstNode ast, int columnsRight, int rowsDown)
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

    private void MoveReferencesCellInAst(AstNode.Primary.Cell cell, int columnsRight, int rowsDown)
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

    private void MoveReferencesRangeInAst(AstNode.Primary.Range range, int columnsRight, int rowsDown)
    {
        MoveReferencesCellInAst(range.Start, columnsRight, rowsDown);
        MoveReferencesCellInAst(range.End  , columnsRight, rowsDown);
    }

    /// <summary>
    /// Takes a cell, and returns it's raw input,
    /// with all of the old cell references replaced by new references.
    /// <summary>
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

    private void ReplaceReferencesInAst(AstNode ast, CellKey oldKey, CellKey newKey)
    {
        switch (ast)
        {
            case AstNode.Primary.Cell cell:
                ReplaceCellReferenceInAst(cell, oldKey, newKey);
                break;

            // case AstNode.Primary.Range range:
            //     ReplaceCellReferenceInAst(range.Start, oldKey, newKey);
            //     ReplaceCellReferenceInAst(range.End, oldKey, newKey);
            //     break;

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
