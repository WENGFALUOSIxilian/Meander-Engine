using System.Globalization;
using System.Text;

namespace ME.Mgs.Compiler;

/// <summary>One-pass scanner. The txt payload is a distinct lexical mode, never code.</summary>
public sealed class Lexer
{
    private readonly SourceText _source;
    private readonly DiagnosticBag _diagnostics;
    private readonly List<Token> _tokens = [];
    private int _position;
    private Lexer(SourceText source) { _source = source; _diagnostics = new(source); }
    public static LexResult Lex(SourceText source)
        => new Lexer(source ?? throw new ArgumentNullException(nameof(source))).Scan();

    private string Text => _source.Text;
    private bool AtEnd => _position >= Text.Length;
    private char Current => Peek(0);
    private char Peek(int offset)
    {
        int index = _position + offset;
        return index < Text.Length ? Text[index] : '\0';
    }
    private static bool IsNewLine(char c) => c is '\r' or '\n';
    private static bool IsHorizontalSpace(char c) => char.IsWhiteSpace(c) && !IsNewLine(c);
    private static bool IsDigit(char c) => c is >= '0' and <= '9';
    private SourceSpan From(int start) => SourceSpan.Between(start, _position);

    private void Add(TokenKind kind, int start, string? value = null)
    {
        var span = From(start);
        _tokens.Add(new(kind, span, _source.Slice(span), value));
    }
    private bool TryIdentifierRune(int index, bool first, out int width)
    {
        width = 0;
        if (index >= Text.Length || !Rune.TryGetRuneAt(Text, index, out Rune rune)) return false;
        var category = Rune.GetUnicodeCategory(rune);
        bool letter = category is UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter
            or UnicodeCategory.TitlecaseLetter or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter
            or UnicodeCategory.LetterNumber;
        bool valid = rune.Value == '_' || letter || (!first && category is
            UnicodeCategory.DecimalDigitNumber or UnicodeCategory.NonSpacingMark or
            UnicodeCategory.SpacingCombiningMark or UnicodeCategory.ConnectorPunctuation);
        if (!valid) return false;
        width = rune.Utf16SequenceLength;
        return true;
    }
    private void ScanIdentifier()
    {
        int start = _position;
        TryIdentifierRune(_position, true, out int width);
        _position += width;
        while (TryIdentifierRune(_position, false, out width)) _position += width;
        var word = _source.Slice(From(start));
        var kind = TokenFacts.KeywordKind(word);
        Add(kind, start);
        if (kind == TokenKind.TxtKeyword) ScanText();
    }
    private LexResult Scan()
    {
        while (!AtEnd)
        {
            int start = _position;
            if (IsNewLine(Current))
            {
                if (Current == '\r' && Peek(1) == '\n') _position++;
                _position++;
                Add(TokenKind.NewLine, start);
            }
            else if (IsHorizontalSpace(Current)) _position++;
            else if (TryIdentifierRune(_position, true, out _)) ScanIdentifier();
            else if (IsDigit(Current))
            {
                do _position++; while (!AtEnd && IsDigit(Current));
                Add(TokenKind.Integer, start, _source.Slice(From(start)));
            }
            else if (Current == '"') ScanString();
            else if (Current == '/' && Peek(1) == '/')
            {
                _position += 2;
                while (!AtEnd && !IsNewLine(Current)) _position++;
                Add(TokenKind.Comment, start);
            }
            else ScanSymbol();
        }
        Add(TokenKind.Eof, _position);
        return new(Array.AsReadOnly(_tokens.ToArray()), _diagnostics.Freeze());
    }
    private void ScanSymbol()
    {
        int start = _position;
        var two = (Current, Peek(1)) switch
        {
            ('+', '+') => TokenKind.PlusPlus, ('-', '-') => TokenKind.MinusMinus,
            ('+', '=') => TokenKind.PlusAssign, ('-', '=') => TokenKind.MinusAssign,
            ('*', '=') => TokenKind.StarAssign, ('/', '=') => TokenKind.SlashAssign,
            ('%', '=') => TokenKind.PercentAssign, ('=', '=') => TokenKind.EqualEqual,
            ('!', '=') => TokenKind.BangEqual, ('>', '=') => TokenKind.GreaterEqual,
            ('<', '=') => TokenKind.LessEqual, ('&', '&') => TokenKind.AndAnd,
            ('|', '|') => TokenKind.OrOr, _ => TokenKind.Bad
        };
        if (two != TokenKind.Bad) { _position += 2; Add(two, start); return; }
        var kind = Current switch
        {
            '+' => TokenKind.Plus, '-' => TokenKind.Minus, '*' => TokenKind.Star,
            '/' => TokenKind.Slash, '%' => TokenKind.Percent, '=' => TokenKind.Assign,
            '!' => TokenKind.Bang, '>' => TokenKind.Greater, '<' => TokenKind.Less,
            '(' => TokenKind.OpenParen, ')' => TokenKind.CloseParen,
            '{' => TokenKind.OpenBrace, '}' => TokenKind.CloseBrace, _ => TokenKind.Bad
        };
        _position += kind == TokenKind.Bad && Rune.TryGetRuneAt(Text, _position, out var rune)
            ? rune.Utf16SequenceLength : 1;
        Add(kind, start);
        if (kind == TokenKind.Bad)
            _diagnostics.Add(DiagnosticCode.InvalidCharacter, From(start), "非法或暂不支持的字符。");
    }
    private void ScanString()
    {
        int start = _position++;
        var value = new StringBuilder();
        bool closed = false;
        while (!AtEnd && !IsNewLine(Current))
        {
            char c = Current;
            _position++;
            if (c == '"') { closed = true; break; }
            if (c != '\\') { value.Append(c); continue; }
            int escapeStart = _position - 1;
            if (AtEnd || IsNewLine(Current))
            {
                _diagnostics.Add(DiagnosticCode.InvalidEscape, From(escapeStart), "不完整的字符串转义。");
                break;
            }
            char escape = Current;
            _position++;
            switch (escape)
            {
                case '\\': value.Append('\\'); break;
                case '"': value.Append('"'); break;
                case 'n': value.Append('\n'); break;
                case 'r': value.Append('\r'); break;
                case 't': value.Append('\t'); break;
                case '0': value.Append('\0'); break;
                case 'u':
                    int hexStart = _position;
                    while (_position - hexStart < 4 && !AtEnd && Uri.IsHexDigit(Current)) _position++;
                    if (_position - hexStart == 4)
                        value.Append((char)int.Parse(Text.AsSpan(hexStart, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    else _diagnostics.Add(DiagnosticCode.InvalidEscape, From(escapeStart), "Unicode 转义必须包含四位十六进制数字。");
                    break;
                default:
                    _diagnostics.Add(DiagnosticCode.InvalidEscape, From(escapeStart), "暂不支持的字符串转义。");
                    value.Append(escape);
                    break;
            }
        }
        if (!closed) _diagnostics.Add(DiagnosticCode.UnterminatedString, From(start), "字符串缺少结束引号。");
        Add(TokenKind.String, start, value.ToString());
    }
    private void ScanText()
    {
        while (!AtEnd && IsHorizontalSpace(Current)) _position++;
        while (!AtEnd && !IsNewLine(Current) && Current != '}')
        {
            int start = _position;
            if (Current != '{')
            {
                do _position++; while (!AtEnd && !IsNewLine(Current) && Current is not '{' and not '}');
                Add(TokenKind.TextContent, start);
                continue;
            }
            _position++;
            int nameStart = _position;
            bool valid = TryIdentifierRune(_position, true, out int width);
            if (valid)
            {
                _position += width;
                while (TryIdentifierRune(_position, false, out width)) _position += width;
            }
            if (valid && !AtEnd && Current == '}')
            {
                string name = Text.Substring(nameStart, _position - nameStart);
                _position++;
                Add(TokenKind.Interpolation, start, name);
            }
            else
            {
                // Recover within the current logical line, never swallow a following line or loop.
                while (!AtEnd && !IsNewLine(Current) && Current is not '}' and not '{') _position++;
                if (!AtEnd && Current == '}') _position++;
                _diagnostics.Add(DiagnosticCode.InvalidInterpolation, From(start),
                    "txt 插值必须采用 {变量名}；复杂表达式和大括号转义尚未定义。");
                Add(TokenKind.Bad, start);
            }
        }
    }
}
