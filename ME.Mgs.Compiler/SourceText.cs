namespace ME.Mgs.Compiler;

/// <summary>Zero-based UTF-16 source range; End is exclusive.</summary>
public readonly record struct SourceSpan
{
    public int Start { get; }
    public int Length { get; }
    public int End => checked(Start + Length);
    public SourceSpan(int start, int length)
    {
        if (start < 0 || length < 0 || start > int.MaxValue - length)
            throw new ArgumentOutOfRangeException(nameof(start));
        Start = start;
        Length = length;
    }
    public static SourceSpan Between(int start, int end) => new(start, checked(end - start));
    public static SourceSpan Cover(SourceSpan first, SourceSpan last)
        => Between(Math.Min(first.Start, last.Start), Math.Max(first.End, last.End));
}

/// <summary>One-based logical line and UTF-16 column, suitable for Android text offsets.</summary>
public readonly record struct SourceLocation(int Line, int Column);

public sealed class SourceText
{
    private readonly int[] _lineStarts;
    public string Text { get; }
    public string FilePath { get; }
    public int Length => Text.Length;
    public int LineCount => _lineStarts.Length;

    public SourceText(string text, string filePath = "")
    {
        Text = text ?? throw new ArgumentNullException(nameof(text));
        FilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        var starts = new List<int> { 0 };
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r')
            {
                if (i + 1 < text.Length && text[i + 1] == '\n') i++;
                starts.Add(i + 1);
            }
            else if (text[i] == '\n') starts.Add(i + 1);
        }
        _lineStarts = starts.ToArray();
    }

    public SourceLocation GetLocation(int offset)
    {
        if ((uint)offset > (uint)Length) throw new ArgumentOutOfRangeException(nameof(offset));
        int index = Array.BinarySearch(_lineStarts, offset);
        if (index < 0) index = ~index - 1;
        return new(index + 1, offset - _lineStarts[index] + 1);
    }

    public int GetLineStart(int line)
    {
        if (line <= 0 || line > LineCount) throw new ArgumentOutOfRangeException(nameof(line));
        return _lineStarts[line - 1];
    }

    public string Slice(SourceSpan span) => Text.Substring(span.Start, span.Length);
}
