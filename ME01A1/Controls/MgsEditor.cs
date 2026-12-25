using Android.Content;
using Android.Graphics;
using Android.Text;
using Android.Views;
using Android.Widget;
using ME.Core;
using ME01A1.Views;

namespace ME01A1.Controls;

/// <summary>Single native EditText: Android owns the editable, selection, IME and two-axis scrolling.
/// The line-number gutter is painted in viewport coordinates using the same Layout.</summary>
public sealed class MgsEditor : EditText
{
    private readonly LineIndex _index = new();
    private readonly Paint _numbers = new(PaintFlags.AntiAlias);
    private readonly Paint _gutter = new();
    private readonly Paint _divider = new();
    private int _gutterWidth;
    private int _digits;
    private readonly MgsHighlighting _highlighting = new();
    private MgsCompletionPopup? _completionPopup;
    private MgsCompletionResult? _completion;
    private int _completionLineStart, _completionCaret;
    private bool _completionPending, _accepting;
    private Keycode? _consumedKey;

    public MgsEditor(Context context) : base(context)
    {
        InputType = InputTypes.ClassText | InputTypes.TextFlagMultiLine | InputTypes.TextFlagNoSuggestions;
        SetSingleLine(false);
        // Keep multiline input; only actual newline characters start a new row.
        SetHorizontallyScrolling(true);
        Gravity = GravityFlags.Top | GravityFlags.Left;
        LayoutDirection = LayoutDirection.Ltr;
        Typeface = Typeface.Monospace;
        TextSize = 15;
        SetTextColor(MgsPalette.Default);
        SetBackgroundColor(Ui.Panel); // no platform EditText underline
        SetIncludeFontPadding(true);
        SetLineSpacing(0, 1);
        VerticalScrollBarEnabled = true;
        HorizontalScrollBarEnabled = false;
        ImeOptions = (Android.Views.InputMethods.ImeAction)((int)Android.Views.InputMethods.ImeAction.None | (int)Android.Views.InputMethods.ImeFlags.NoExtractUi);
        _numbers.Color = Ui.Muted;
        _numbers.SetTypeface(Typeface.Monospace);
        _numbers.TextSize = TextSize;
        _numbers.TextAlign = Android.Graphics.Paint.Align.Right;
        _gutter.Color = Ui.Row;
        _divider.Color = Color.ParseColor("#384352");
        TextChanged += (_, _) => { Reindex(); QueueCompletion(); };
        // Leave all input, newline, clipboard and undo behavior to native EditText.
        AddTextChangedListener(_highlighting);
        Reindex();
    }

    private bool HasComposition()
    {
        var editable = EditableText;
        return editable is not null &&
            (Android.Views.InputMethods.BaseInputConnection.GetComposingSpanStart(editable) >= 0 ||
             Android.Views.InputMethods.BaseInputConnection.GetComposingSpanEnd(editable) >= 0);
    }

    // Coalesce rapid native mutations; query only the settled caret and current line.
    // No Parser, whole-document snapshot or modification of composing text.
    private void QueueCompletion()
    {
        if (_accepting || !HasFocus || !Enabled) { HideCompletion(); return; }
        if (_completionPending) return;
        _completionPending = true;
        Post(() =>
        {
            if (!_completionPending) return;
            _completionPending = false;
            RefreshCompletion();
        });
    }

    private MgsCompletionResult? FindCompletion(out int lineStart)
    {
        lineStart = 0;
        var editable = EditableText;
        int caret = SelectionStart;
        if (!HasFocus || !Enabled || !IsShown || editable is null || caret <= 0 ||
            caret != SelectionEnd || caret > editable.Length() || HasComposition()) return null;
        lineStart = Math.Max(TextUtils.LastIndexOf(editable, '\n', caret - 1),
            TextUtils.LastIndexOf(editable, '\r', caret - 1)) + 1;
        int lf = TextUtils.IndexOf(editable, '\n', caret);
        int cr = TextUtils.IndexOf(editable, '\r', caret);
        int end = lf < 0 ? cr : cr < 0 ? lf : Math.Min(lf, cr);
        if (end < 0) end = editable.Length();
        var line = editable.SubSequenceFormatted(lineStart, end)?.ToString() ?? "";
        return MgsCompletionProvider.Complete(line, caret - lineStart);
    }

    private void RefreshCompletion()
    {
        var suggestion = FindCompletion(out int lineStart);
        if (suggestion is null) { HideCompletion(); return; }
        _completion = suggestion;
        _completionLineStart = lineStart;
        _completionCaret = SelectionStart;
        _completionPopup ??= new MgsCompletionPopup(this, AcceptCompletion);
        if (!_completionPopup.Show(suggestion.Items)) HideCompletion();
    }

    private void AcceptCompletion(int index)
    {
        if (_completionPopup?.IsShowing != true || _completion is null ||
            index < 0 || index >= _completion.Items.Count) { HideCompletion(); return; }
        string keyword = _completion.Items[index].Keyword;
        // Revalidate at acceptance; never apply stale coordinates after a text/IME change.
        var fresh = FindCompletion(out int lineStart);
        if (fresh is null || lineStart != _completionLineStart || SelectionStart != _completionCaret ||
            fresh.Start != _completion.Start || fresh.Length != _completion.Length ||
            !fresh.Items.Any(item => item.Keyword == keyword)) { HideCompletion(); return; }
        int start = lineStart + fresh.Start, end = start + fresh.Length;
        HideCompletion();
        var editable = EditableText!;
        _accepting = true;
        BeginBatchEdit();
        try
        {
            if (!string.Equals(editable.SubSequenceFormatted(start, end)?.ToString(), keyword, StringComparison.Ordinal))
            {
                using var replacement = new Java.Lang.String(keyword);
                editable.Replace(start, end, replacement);
            }
            SetSelection(start + keyword.Length);
        }
        finally { EndBatchEdit(); _accepting = false; }
    }

    internal void HideCompletion()
    {
        _completionPending = false;
        _completion = null;
        _completionPopup?.Hide();
    }

    protected override void OnSelectionChanged(int selStart, int selEnd)
    {
        base.OnSelectionChanged(selStart, selEnd);
        // Native typing often moves the caret before the coalesced refresh runs.
        _completionPopup?.Hide();
        _completion = null;
    }

    protected override void OnFocusChanged(bool focused, FocusSearchDirection direction, Rect? previouslyFocusedRect)
    {
        base.OnFocusChanged(focused, direction, previouslyFocusedRect);
        if (!focused) HideCompletion();
    }

    protected override void OnWindowVisibilityChanged(ViewStates visibility)
    {
        base.OnWindowVisibilityChanged(visibility);
        if (visibility != ViewStates.Visible) HideCompletion();
    }

    protected override void OnDetachedFromWindow()
    {
        HideCompletion();
        _completionPopup?.Dispose();
        _completionPopup = null;
        base.OnDetachedFromWindow();
    }

    protected override void OnScrollChanged(int l, int t, int oldl, int oldt)
    {
        base.OnScrollChanged(l, t, oldl, oldt);
        if (_completionPopup?.IsShowing == true) _completionPopup.Reposition();
    }

    protected override void OnSizeChanged(int w, int h, int oldw, int oldh)
    {
        base.OnSizeChanged(w, h, oldw, oldh);
        if (_completionPopup?.IsShowing == true)
            Post(() => { if (_completionPopup?.IsShowing == true) _completionPopup.Reposition(); });
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (e?.ActionMasked == MotionEventActions.Down) HideCompletion();
        return base.OnTouchEvent(e);
    }

    public override bool OnKeyDown(Keycode keyCode, KeyEvent? e)
    {
        if (_completionPopup?.IsShowing == true && !HasComposition() &&
            (e is null || (e.Flags & KeyEventFlags.SoftKeyboard) == 0))
        {
            switch (keyCode)
            {
                case Keycode.DpadUp: _completionPopup.Move(-1); break;
                case Keycode.DpadDown: _completionPopup.Move(1); break;
                case Keycode.Enter: case Keycode.Tab: AcceptCompletion(_completionPopup.Selected); break;
                case Keycode.Escape: HideCompletion(); break;
                default: return base.OnKeyDown(keyCode, e);
            }
            _consumedKey = keyCode;
            return true;
        }
        return base.OnKeyDown(keyCode, e);
    }

    public override bool OnKeyUp(Keycode keyCode, KeyEvent? e)
    {
        if (_consumedKey == keyCode) { _consumedKey = null; return true; }
        return base.OnKeyUp(keyCode, e);
    }

    private void Reindex()
    {
        _index.Update(Text ?? string.Empty);
        int digits = Math.Max(3, _index.LineCount.ToString(System.Globalization.CultureInfo.InvariantCulture).Length);
        if (digits != _digits)
        {
            _digits = digits;
            _gutterWidth = (int)Math.Ceiling(_numbers.MeasureText(new string('8', digits))) + Ui.Dp(Context!, 16);
            SetPadding(_gutterWidth + Ui.Dp(Context!, 8), Ui.Dp(Context!, 10),
                Ui.Dp(Context!, 12), Ui.Dp(Context!, 10));
        }
        Invalidate();
    }

    protected override void OnDraw(Canvas canvas)
    {
        base.OnDraw(canvas);
        if (_completionPopup?.IsShowing == true && HasComposition()) HideCompletion();
        var layout = Layout;
        if (layout is null || layout.LineCount == 0) return;

        // TextView's canvas is scrolled in content coordinates. Convert the visible
        // viewport to the same coordinates; padding and baselines come from TextView.
        int sx = ScrollX, sy = ScrollY;
        int top = TotalPaddingTop;
        int first = layout.GetLineForVertical(Math.Max(0, sy - top));
        int last = layout.GetLineForVertical(Math.Max(0, sy + Height - top));
        int saved = canvas.Save();
        try
        {
            canvas.ClipRect(sx, sy, sx + _gutterWidth, sy + Height);
            canvas.DrawRect(sx, sy, sx + _gutterWidth, sy + Height, _gutter);
            canvas.DrawRect(sx + _gutterWidth - 1, sy, sx + _gutterWidth, sy + Height, _divider);
            // The gutter stays fixed on the viewport as the native text pans.
            // Number only logical line starts, using the actual native baseline.
            for (int i = first; i <= last && i < layout.LineCount; i++)
            {
                int number = _index.NumberAtStart(layout.GetLineStart(i));
                if (number == 0) continue;
                float baseline = top + layout.GetLineBaseline(i);
                canvas.DrawText(number.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    sx + _gutterWidth - Ui.Dp(Context!, 8), baseline, _numbers);
            }
        }
        finally { canvas.RestoreToCount(saved); }
    }
}
