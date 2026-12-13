namespace MiniSheets.Core.Formula;

/// <summary>
/// Stores Token positional and other information.<br/>
/// TODO: It might make sense to eventually make TokenInfo a part of every Token.
/// </summary>
public record struct TokenInfo
{
    public required int Start  { get; init; }
    public required int Length { get; init; }
}
