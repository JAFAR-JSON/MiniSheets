namespace MiniSheets.Core.Model;

/// <summary>
/// Stores AstNode positional and other information.<br/>
/// TODO: It might make sense to eventually make TokenInfo a part of every Token.
/// </summary>
public record struct AstNodeInfo
{
    public required int Start  { get; init; }
    public required int Length { get; init; }
}
