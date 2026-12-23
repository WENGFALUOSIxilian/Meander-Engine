using System.Globalization;

namespace ME01A1.Controls;

/// <summary>Editor-only lexical roles, not an interpreter or a grammar validator.</summary>
internal enum MgsTokenKind
{
    Flow, Instruction, Variable, Reference, Number, Narrative, Node, Operator
}

internal readonly record struct MgsToken(int Start, int Length, MgsTokenKind Kind);

internal static class MgsLexing
{
    // Each logical line is independent in MGS 0.1.0. Never match commands inside payloads.
    internal static List<MgsToken> Tokenize(ReadOnlySpan<char> line)
    {
        var tokens = new List<MgsToken>();
        if (!line.IsEmpty && line[^1] == '\r') line = line[..^1];
        int start = SkipSpace(line, 0);
        int end = start;
        while (end < line.Length && !char.IsWhiteSpace(line[end])) end++;
        if (start == end) return tokens;
        var command = line[start..end];
        bool flow = command.SequenceEqual("label") || command.SequenceEqual("choose") || command.SequenceEqual("jump");
        bool instruction = command.SequenceEqual("number") || command.SequenceEqual("txt");
        if (!flow && !instruction) return tokens;

        tokens.Add(new MgsToken(start, end - start, flow ? MgsTokenKind.Flow : MgsTokenKind.Instruction));
        int payload = SkipSpace(line, end);
        if (payload == line.Length) return tokens;

        if (command.SequenceEqual("txt"))
        {
            AddNarrative(line, payload, line.Length, tokens);
        }
        else if (command.SequenceEqual("label") || command.SequenceEqual("jump"))
        {
            AddName(line, payload, MgsTokenKind.Node, tokens);
        }
        else if (command.SequenceEqual("number"))
        {
            int nameEnd = NameEnd(line, payload);
            if (nameEnd == payload || (nameEnd < line.Length && !char.IsWhiteSpace(line[nameEnd]) && line[nameEnd] != '=')) return tokens;
            tokens.Add(new MgsToken(payload, nameEnd - payload, MgsTokenKind.Variable));
            int eq = SkipSpace(line, nameEnd);
            if (eq == line.Length || line[eq] != '=') return tokens; // legacy space-only declaration is not recognized
            tokens.Add(new MgsToken(eq, 1, MgsTokenKind.Operator));
            int value = SkipSpace(line, eq + 1);
            int valueEnd = value;
            while (valueEnd < line.Length && !char.IsWhiteSpace(line[valueEnd])) valueEnd++;
            if (IsNumericLiteral(line[value..valueEnd]))
                tokens.Add(new MgsToken(value, valueEnd - value, MgsTokenKind.Number));
        }
        else // choose: narrative -> target, no execution semantics
        {
            int relativeArrow = line[payload..].IndexOf("->", StringComparison.Ordinal);
            if (relativeArrow < 0) AddNarrative(line, payload, line.Length, tokens);
            else
            {
                int arrow = payload + relativeArrow;
                AddNarrative(line, payload, arrow, tokens);
                tokens.Add(new MgsToken(arrow, 2, MgsTokenKind.Operator));
                AddName(line, SkipSpace(line, arrow + 2), MgsTokenKind.Node, tokens);
            }
        }
        return tokens;
    }

    private static void AddNarrative(ReadOnlySpan<char> line, int start, int end, List<MgsToken> tokens)
    {
        int from = start;
        for (int i = start; i < end;)
        {
            if (line[i] == '{')
            {
                int nameEnd = NameEnd(line[..end], i + 1);
                if (nameEnd > i + 1 && nameEnd < end && line[nameEnd] == '}')
                {
                    if (i > from) tokens.Add(new MgsToken(from, i - from, MgsTokenKind.Narrative));
                    tokens.Add(new MgsToken(i, nameEnd + 1 - i, MgsTokenKind.Reference));
                    i = from = nameEnd + 1;
                    continue;
                }
            }
            i++;
        }
        if (end > from) tokens.Add(new MgsToken(from, end - from, MgsTokenKind.Narrative));
    }

    private static void AddName(ReadOnlySpan<char> line, int start, MgsTokenKind role, List<MgsToken> tokens)
    {
        int end = NameEnd(line, start);
        if (end > start && (end == line.Length || char.IsWhiteSpace(line[end])))
            tokens.Add(new MgsToken(start, end - start, role));
    }

    private static int NameEnd(ReadOnlySpan<char> line, int start)
    {
        if (start >= line.Length || !(char.IsLetter(line[start]) || line[start] == '_')) return start;
        int end = start + 1;
        while (end < line.Length && (char.IsLetterOrDigit(line[end]) || line[end] == '_' ||
               char.GetUnicodeCategory(line[end]) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark))
            end++;
        return end;
    }

    private static int SkipSpace(ReadOnlySpan<char> line, int i)
    {
        while (i < line.Length && char.IsWhiteSpace(line[i])) i++;
        return i;
    }

    private static bool IsNumericLiteral(ReadOnlySpan<char> value)
    {
        if (value.IsEmpty) return false;
        int i = value[0] is '+' or '-' ? 1 : 0;
        int digits = 0;
        bool dot = false;
        for (; i < value.Length; i++)
        {
            if (value[i] is >= '0' and <= '9') digits++;
            else if (value[i] == '.' && !dot) dot = true;
            else return false;
        }
        return digits > 0;
    }

    /// <summary>Return complete affected logical lines in the *new* editable after replacement.</summary>
    internal static (int Start, int End) AffectedLines(int length, int changeStart, int insertedLength, Func<int, char> charAt)
        => AffectedLines(length, changeStart, insertedLength,
            i => { while (i >= 0 && charAt(i) != '\n') i--; return i; },
            i => { while (i < length && charAt(i) != '\n') i++; return i == length ? -1 : i; });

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
