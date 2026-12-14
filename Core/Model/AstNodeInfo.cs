namespace MiniSheets.Core.Model;

/// <summary>
/// Stores AstNode positional and other information.<br/>
/// TODO: It might make sense to eventually make AstNodeInfo a part of every AstNode.
/// </summary>
public struct AstNodeInfo
{
    public required int Start  { get; init; }
    public required int Length { get; init; }
}
