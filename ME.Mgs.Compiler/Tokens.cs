namespace ME.Mgs.Compiler;

public enum TokenKind
{
    Bad, Eof, NewLine, Comment,
    Identifier, Integer, String,
    IntKeyword, StringKeyword, VarKeyword, IfKeyword, ElseKeyword,
    LabelKeyword, TxtKeyword, EndKeyword, ChooseKeyword, ButtonKeyword,
    TextContent, Interpolation,
    OpenParen, CloseParen, OpenBrace, CloseBrace,
    Plus, Minus, Star, Slash, Percent,
    Assign, PlusAssign, MinusAssign, StarAssign, SlashAssign, PercentAssign,
    PlusPlus, MinusMinus,
    EqualEqual, BangEqual, Greater, Less, GreaterEqual, LessEqual,
    AndAnd, OrOr, Bang
}

/// <summary>Raw Lexeme exactly matches source; Value decodes strings or holds an interpolation name.
/// Integer values remain raw decimal text until future semantic analysis.</summary>
public sealed record Token(TokenKind Kind, SourceSpan Span, string Lexeme,
    string? Value = null, bool IsMissing = false);

public sealed record LexResult(IReadOnlyList<Token> Tokens, IReadOnlyList<Diagnostic> Diagnostics);

public static class TokenFacts
{
    // The lexer and editor use this single case-sensitive keyword table.
    private static readonly IReadOnlyDictionary<string, TokenKind> Keywords =
        new System.Collections.ObjectModel.ReadOnlyDictionary<string, TokenKind>(
            new Dictionary<string, TokenKind>(StringComparer.Ordinal)
            {
                ["int"] = TokenKind.IntKeyword, ["string"] = TokenKind.StringKeyword,
                ["var"] = TokenKind.VarKeyword, ["Label"] = TokenKind.LabelKeyword,
                ["txt"] = TokenKind.TxtKeyword, ["if"] = TokenKind.IfKeyword,
                ["else"] = TokenKind.ElseKeyword, ["end"] = TokenKind.EndKeyword,
                ["Choose"] = TokenKind.ChooseKeyword, ["Button"] = TokenKind.ButtonKeyword
            });

    public static IReadOnlyDictionary<string, TokenKind> KeywordKinds => Keywords;
    public static TokenKind KeywordKind(string word) =>
        Keywords.TryGetValue(word, out var kind) ? kind : TokenKind.Identifier;

    public static bool IsAssignment(TokenKind kind) => kind is TokenKind.Assign or
        TokenKind.PlusAssign or TokenKind.MinusAssign or TokenKind.StarAssign or
        TokenKind.SlashAssign or TokenKind.PercentAssign;

    public static int BinaryPrecedence(TokenKind kind) => kind switch
    {
        TokenKind.Assign or TokenKind.PlusAssign or TokenKind.MinusAssign or
        TokenKind.StarAssign or TokenKind.SlashAssign or TokenKind.PercentAssign => 1,
        TokenKind.OrOr => 2,
        TokenKind.AndAnd => 3,
        TokenKind.EqualEqual or TokenKind.BangEqual => 4,
        TokenKind.Greater or TokenKind.Less or TokenKind.GreaterEqual or TokenKind.LessEqual => 5,
        TokenKind.Plus or TokenKind.Minus => 6,
        TokenKind.Star or TokenKind.Slash or TokenKind.Percent => 7,
        _ => 0
    };

    public static bool IsPrefix(TokenKind kind) => kind is TokenKind.Plus or
        TokenKind.Minus or TokenKind.Bang or TokenKind.PlusPlus or TokenKind.MinusMinus;
    public static bool IsPostfix(TokenKind kind) => kind is TokenKind.PlusPlus or TokenKind.MinusMinus;
}
