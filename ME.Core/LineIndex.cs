namespace ME.Core;

/// <summary>Logical line starts, expressed in UTF-16 offsets just like Android Layout.</summary>
public sealed class LineIndex
{
    private readonly List<int> _starts = new() { 0 };
    public int LineCount => _starts.Count;
    public void Update(string text)
    {
        _starts.Clear();
        _starts.Add(0);
        for (int i = 0; i < text.Length; i++)
            if (text[i] == '\n') _starts.Add(i + 1);
    }

    // Continuation rows on auto-wrap have no number.
    public int NumberAtStart(int utf16Offset)
    {
        int at = _starts.BinarySearch(utf16Offset);
        return at < 0 ? 0 : at + 1;
    }
}
