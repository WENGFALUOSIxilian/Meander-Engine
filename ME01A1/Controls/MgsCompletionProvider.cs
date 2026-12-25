using ME.Mgs.Compiler;

namespace ME01A1.Controls;

internal sealed record MgsCompletionItem(string Keyword, string Description, TokenKind Kind);
internal sealed record MgsCompletionResult(int Start, int Length, IReadOnlyList<MgsCompletionItem> Items);

/// <summary>Pure lexical completion; the Android view owns caret, IME and acceptance.
/// Future semantic providers can return the same replacement range and items.</summary>
internal static class MgsCompletionProvider
{
    private static string? Description(TokenKind kind) => kind switch
    {
        TokenKind.IntKeyword => "32位整数类型",
        TokenKind.StringKeyword => "字符串类型",
        TokenKind.VarKeyword => "自动类型推断",
        TokenKind.LabelKeyword => "定义剧情逻辑块",
        TokenKind.TxtKeyword => "输出剧情文本",
        TokenKind.IfKeyword => "条件判断",
        TokenKind.ElseKeyword => "条件分支",
        TokenKind.EndKeyword => "结束当前脚本",
        _ => null
    };

    private static readonly MgsCompletionItem[] Keywords = TokenFacts.KeywordKinds
        .Where(pair => Description(pair.Value) is not null)
        .Select(pair => new MgsCompletionItem(pair.Key, Description(pair.Value)!, pair.Value))
        .OrderBy(item => item.Keyword, StringComparer.Ordinal).ToArray();

    /// <param name="line">Complete current lexical line, without newline.</param>
    internal static MgsCompletionResult? Complete(string line, int caret)
    {
        if (caret <= 0 || caret > line.Length) return null;
        var result = Lexer.Lex(new SourceText(line));
        bool txt = false;
        foreach (var token in result.Tokens)
        {
            int start = token.Span.Start, end = token.Span.End;
            if (start >= caret) break;
            if (token.Kind == TokenKind.TxtKeyword && caret > end) txt = true;
            if (txt && token.Kind == TokenKind.CloseBrace) txt = false;
            if (txt) continue;
            if (token.Kind == TokenKind.Comment && caret <= end) return null;
            if (token.Kind == TokenKind.String && (caret < end ||
                (caret == end && result.Diagnostics.Any(d => d.Code == DiagnosticCode.UnterminatedString && d.Span.Start == start))))
                return null;
            if (caret > end || (token.Kind != TokenKind.Identifier && Description(token.Kind) is null)) continue;
            ReadOnlySpan<char> prefix = line.AsSpan(start, caret - start);
            // Avoid allocating a prefix string and honor ordinal/case-sensitive MGS keywords.
            var items = new List<MgsCompletionItem>(2);
            foreach (var item in Keywords)
                if (item.Keyword.AsSpan().StartsWith(prefix, StringComparison.Ordinal))
                    items.Add(item);
            if (items.Count == 0) return null;
            items.Sort((a, b) =>
            {
                int exact = (b.Keyword.Length == caret - start).CompareTo(a.Keyword.Length == caret - start);
                return exact != 0 ? exact : StringComparer.Ordinal.Compare(a.Keyword, b.Keyword);
            });
            return new(start, token.Span.Length, items);
        }
        return null;
    }
}
