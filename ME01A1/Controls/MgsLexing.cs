using ME.Mgs.Compiler;

namespace ME01A1.Controls;

/// <summary>Paint roles derived from compiler tokens, not a second grammar.</summary>
internal enum MgsTokenKind
{
    Flow, Instruction, Variable, Reference, Number, Narrative, Node, Operator, Comment
}

internal readonly record struct MgsToken(int Start, int Length, MgsTokenKind Kind);

internal static class MgsLexing
{
    internal static List<MgsToken> Tokenize(ReadOnlySpan<char> line)
    {
        var result = new List<MgsToken>();
        var lexed = Lexer.Lex(new SourceText(line.ToString()));
        bool labelName = false;
        foreach (var token in lexed.Tokens)
        {
            MgsTokenKind? role = token.Kind switch
            {
                TokenKind.IntKeyword or TokenKind.StringKeyword or TokenKind.VarKeyword or TokenKind.TxtKeyword => MgsTokenKind.Instruction,
                TokenKind.LabelKeyword or TokenKind.IfKeyword or TokenKind.ElseKeyword or TokenKind.EndKeyword => MgsTokenKind.Flow,
                TokenKind.Identifier => labelName ? MgsTokenKind.Node : MgsTokenKind.Variable,
                TokenKind.Integer => MgsTokenKind.Number,
                TokenKind.String or TokenKind.TextContent => MgsTokenKind.Narrative,
                TokenKind.Interpolation => MgsTokenKind.Reference,
                TokenKind.Comment => MgsTokenKind.Comment,
                TokenKind.OpenParen or TokenKind.CloseParen or TokenKind.OpenBrace or TokenKind.CloseBrace => MgsTokenKind.Operator,
                _ when TokenFacts.BinaryPrecedence(token.Kind) > 0 || TokenFacts.IsPrefix(token.Kind) || TokenFacts.IsPostfix(token.Kind) => MgsTokenKind.Operator,
                _ => null // invalid and reserved tokens retain default foreground
            };
            if (role is not null && token.Span.Length > 0)
                result.Add(new(token.Span.Start, token.Span.Length, role.Value));
            labelName = token.Kind == TokenKind.LabelKeyword;
        }
        return result;
    }

    /// <summary>Return complete affected logical lines in the *new* editable after replacement.</summary>
    internal static (int Start, int End) AffectedLines(int length, int changeStart, int insertedLength, Func<int, char> charAt)
        => AffectedLines(length, changeStart, insertedLength,
            i => { while (i >= 0 && charAt(i) is not ('\n' or '\r')) i--; return i; },
            i => { while (i < length && charAt(i) is not ('\n' or '\r')) i++; return i == length ? -1 : i; });

    // Android supplies native TextUtils searches rather than one JNI call per character.
    internal static (int Start, int End) AffectedLines(int length, int changeStart, int insertedLength,
        Func<int, int> previousNewline, Func<int, int> nextNewline)
    {
        int at = Math.Clamp(changeStart, 0, length);
        int after = Math.Clamp(at + Math.Max(0, insertedLength), at, length);
        int start = at == 0 ? 0 : previousNewline(at - 1) + 1;
        int delimiter = after == length ? -1 : nextNewline(after);
        return (start, delimiter < 0 ? length : delimiter + 1);
    }
}
