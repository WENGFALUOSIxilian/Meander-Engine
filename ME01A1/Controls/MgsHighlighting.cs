using Android.Graphics;
using Android.Text;
using Android.Text.Style;

namespace ME01A1.Controls;

internal static class MgsPalette
{
    internal static readonly Color Default = Color.ParseColor("#D4D4D4");
    internal static readonly Color Flow = Color.ParseColor("#C586C0");
    internal static readonly Color Instruction = Color.ParseColor("#569CD6");
    internal static readonly Color Variable = Color.ParseColor("#9CDCFE");
    internal static readonly Color Number = Color.ParseColor("#B5CEA8");
    internal static readonly Color Narrative = Color.ParseColor("#CE9178");
    internal static readonly Color Node = Color.ParseColor("#DCDCAA");

    internal static Color ColorFor(MgsTokenKind kind) => kind switch
    {
        MgsTokenKind.Flow => Flow,
        MgsTokenKind.Instruction => Instruction,
        MgsTokenKind.Variable or MgsTokenKind.Reference => Variable,
        MgsTokenKind.Number => Number,
        MgsTokenKind.Narrative => Narrative,
        MgsTokenKind.Node => Node,
        _ => Default
    };
}

// Paint-only span. NoCopySpan prevents editor adornments from being copied into
// undo buffers, clipboard text, or composition replacements.
internal sealed class MgsHighlightSpan : ForegroundColorSpan, INoCopySpan
{
    internal MgsHighlightSpan(Color color) : base(color) { }
}

/// <summary>Refresh just the logical lines touched by each edit, on the UI thread.
/// Never replace the editable, text, selection, or foreign (IME) spans.</summary>
internal sealed class MgsHighlighting : Java.Lang.Object, ITextWatcher
{
    private static readonly Java.Lang.Class SpanClass = Java.Lang.Class.FromType(typeof(ForegroundColorSpan));
    private bool _refreshing;
    private int _start, _count;
    private bool _pending;

    public void BeforeTextChanged(Java.Lang.ICharSequence? s, int start, int count, int after) { }

    public void OnTextChanged(Java.Lang.ICharSequence? s, int start, int before, int count)
    {
        if (_refreshing) return;
        _start = start;
        _count = count;
        _pending = true;
    }

    public void AfterTextChanged(IEditable? s)
    {
        if (_refreshing || !_pending || s is null) return;
        _pending = false;
        _refreshing = true;
        try
        {
            int length = s.Length();
            var (start, end) = MgsLexing.AffectedLines(length, _start, _count,
                i => TextUtils.LastIndexOf(s, '\n', i), i => TextUtils.IndexOf(s, '\n', i));

            // Existing spans are shifted by Android itself on each edit. Retain an
            // identical span (same range and color) instead of removing/re-adding
            // it: ordinary typing in the middle of a narrative often needs no
            // paint-span mutations at all.
            var existing = new Dictionary<(int Start, int End, int Color), MgsHighlightSpan>();
            var obsolete = new List<MgsHighlightSpan>();
            var spans = s.GetSpans(start, end, SpanClass);
            if (spans is not null)
            {
                foreach (var item in spans)
                {
                    // Never touch framework/IME/foreign spans.
                    if (item is not MgsHighlightSpan span) continue;
                    int a = s.GetSpanStart(span), b = s.GetSpanEnd(span);
                    if (a == b) { obsolete.Add(span); continue; }
                    if (a >= end || b <= start) continue;
                    if (!existing.TryAdd((a, b, span.ForegroundColor), span)) obsolete.Add(span);
                }
            }

            var added = new List<(int Start, int End, Color Color)>();
            if (end > start)
            {
                // Materialize only affected logical lines, not the complete file.
                string region = s.SubSequenceFormatted(start, end)?.ToString() ?? "";
                int lineOffset = 0;
                while (lineOffset < region.Length)
                {
                    int newline = region.IndexOf('\n', lineOffset);
                    int lineEnd = newline < 0 ? region.Length : newline;
                    foreach (var token in MgsLexing.Tokenize(region.AsSpan(lineOffset, lineEnd - lineOffset)))
                    {
                        int absolute = start + lineOffset + token.Start;
                        var color = MgsPalette.ColorFor(token.Kind);
                        var desired = (absolute, absolute + token.Length, color.ToArgb());
                        if (!existing.Remove(desired)) added.Add((absolute, absolute + token.Length, color));
                    }
                    if (newline < 0) break;
                    lineOffset = newline + 1;
                }
            }
            foreach (var span in obsolete) s.RemoveSpan(span);
            foreach (var span in existing.Values) s.RemoveSpan(span);
            foreach (var token in added)
                s.SetSpan(new MgsHighlightSpan(token.Color), token.Start, token.End, SpanTypes.ExclusiveExclusive);
        }
        finally { _refreshing = false; }
    }
}
