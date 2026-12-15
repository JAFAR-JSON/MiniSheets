using MiniSheets.Core.Formula;

namespace MiniSheets.Tests;

public class LexerTests
{
    [Fact]
    public void Lexer_InputIsEmptyString_ReturnsEmptyTokenList()
    {
        // Arrange
        Lexer lexer = new Lexer();
        Token[] testTokens = { };

        // Act
        Token[] tokenizedText = lexer.TokenizeText("") ?? [];

        // Assert
        Assert.True(tokenizedText.SequenceEqual(testTokens), "Empty string should return empty token list.");
    }

    [Fact]
    public void Lexer_ComparingTwoIdenticalStrings_Equals()
    {
        // Arrange
        Lexer lexer = new Lexer();
        Token[] testTokens = { new Token.Str("Hello") };

        // Act
        Token[] tokenizedText = lexer.TokenizeText("\"Hello\"") ?? [];

        // Assert
        Assert.True(tokenizedText.SequenceEqual(testTokens), "String values are not equal.");
    }

    [Fact]
    public void Lexer_ComplexArithmeticOperation_ReturnsCorrectList()
    {
        // Arrange
        Lexer lexer = new Lexer();
        Token[] testTokens =
        {
            new Token.Number("2"),
            new Token.Star(),
            new Token.Number("3"),
            new Token.Plus(),
            new Token.LeftParenthesis(),
            new Token.Number("5"),
            new Token.Percent(),
            new Token.Slash(),
            new Token.Number("5"),
            new Token.RightParenthesis()
        };

        // Act
        Token[] tokenizedText = lexer.TokenizeText("2*3+(5%/5)") ?? [];

        // Assert
        Assert.True(tokenizedText.SequenceEqual(testTokens), "Tokenizing is incorrect.");
    }
}
