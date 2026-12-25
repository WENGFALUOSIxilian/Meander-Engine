using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using ME01A1.Views;

namespace ME01A1.Controls;

/// <summary>Non-focusable native popup: the EditText retains its input connection.
/// No editing or lexical decisions are made in this view.</summary>
internal sealed class MgsCompletionPopup : IDisposable
{
    private readonly MgsEditor _editor;
    private readonly PopupWindow _window;
    private readonly ScrollView _scroll;
    private readonly LinearLayout _list;
    private readonly List<(LinearLayout Row, TextView Keyword, TextView Description, EventHandler Click)> _rows = [];
    private static readonly Color SelectedColor = Color.ParseColor("#344456");
    private readonly Action<int> _accept;
    private int _count, _selected;
    private bool _disposed;
    internal bool IsShowing => !_disposed && _window.IsShowing;
    internal int Selected => _selected;

    internal MgsCompletionPopup(MgsEditor editor, Action<int> accept)
    {
        _editor = editor;
        _accept = accept;
        var context = editor.Context!;
        _list = new LinearLayout(context) { Orientation = Orientation.Vertical };
        _list.SetBackgroundColor(Ui.Row);
        _scroll = new ScrollView(context) { FillViewport = false, VerticalScrollBarEnabled = true };
        _scroll.AddView(_list, new ScrollView.LayoutParams(-1, -2));
        var border = new GradientDrawable();
        border.SetColor(Ui.Row);
        border.SetStroke(Ui.Dp(context, 1), Ui.Accent);
        _window = new PopupWindow(_scroll, -2, -2, false)
        {
            Touchable = true, OutsideTouchable = true, ClippingEnabled = true,
            InputMethodMode = InputMethod.Needed,
            SoftInputMode = SoftInput.AdjustResize
        };
        _window.SetBackgroundDrawable(border);
        // Preserve the native editor/IME focus; outside touch dismisses via the platform.
        _scroll.SetPadding(Ui.Dp(context, 1), Ui.Dp(context, 1), Ui.Dp(context, 1), Ui.Dp(context, 1));
    }

    private int Dp(float dp) => Ui.Dp(_editor.Context!, dp);
    private void EnsureRows(int count)
    {
        while (_rows.Count < count)
        {
            int index = _rows.Count;
            var row = Ui.Horizontal(_editor.Context!);
            row.SetPadding(Dp(8), 0, Dp(8), 0);
            var icon = Ui.Label(_editor.Context!, "◆", 15);
            icon.SetTextColor(MgsPalette.Instruction);
            row.AddView(icon, new LinearLayout.LayoutParams(Dp(25), -2));
            var keyword = Ui.Label(_editor.Context!, "", 15);
            keyword.SetTextColor(Ui.Text);
            row.AddView(keyword, new LinearLayout.LayoutParams(Dp(70), -2));
            var description = Ui.Label(_editor.Context!, "", 12, true);
            row.AddView(description, new LinearLayout.LayoutParams(0, -2, 1));
            row.Clickable = true;
            EventHandler clicked = (_, _) => { if (IsShowing && index < _count) _accept(index); };
            row.Click += clicked;
            _list.AddView(row, new LinearLayout.LayoutParams(-1, Dp(48)));
            _rows.Add((row, keyword, description, clicked));
        }
    }

    internal bool Show(IReadOnlyList<MgsCompletionItem> items)
    {
        if (_disposed || items.Count == 0) { Hide(); return false; }
        EnsureRows(items.Count);
        _count = items.Count;
        _selected = 0;
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            row.Row.Visibility = i < _count ? ViewStates.Visible : ViewStates.Gone;
            if (i >= _count) continue;
            row.Keyword.Text = items[i].Keyword;
            row.Description.Text = items[i].Description;
            row.Row.ContentDescription = items[i].Keyword + " " + items[i].Description;
        }
        PaintSelection();
        _scroll.ScrollTo(0, 0);
        return Reposition();
    }

    internal bool Reposition()
    {
        if (_disposed || _count == 0 || !_editor.HasFocus || !_editor.IsShown || _editor.WindowToken is null)
        { Hide(); return false; }
        var layout = _editor.Layout;
        int offset = _editor.SelectionStart;
        if (layout is null || offset < 0 || offset != _editor.SelectionEnd) { Hide(); return false; }

        using var visible = new Rect();
        _editor.GetWindowVisibleDisplayFrame(visible);
        var screen = new int[2];
        var window = new int[2];
        _editor.GetLocationOnScreen(screen);
        _editor.GetLocationInWindow(window);
        int line = layout.GetLineForOffset(offset);
        int caretX = screen[0] + _editor.TotalPaddingLeft + (int)Math.Round(layout.GetPrimaryHorizontal(offset)) - _editor.ScrollX;
        int top = screen[1] + _editor.TotalPaddingTop + layout.GetLineTop(line) - _editor.ScrollY;
        int bottom = screen[1] + _editor.TotalPaddingTop + layout.GetLineBottom(line) - _editor.ScrollY;
        // If scrolled outside the text viewport, don't float an unrelated suggestion.
        if (caretX < screen[0] + _editor.TotalPaddingLeft - Dp(2) ||
            caretX > screen[0] + _editor.Width - _editor.TotalPaddingRight + Dp(2) ||
            bottom <= Math.Max(screen[1], visible.Top) ||
            top >= Math.Min(screen[1] + _editor.Height, visible.Bottom))
        { Hide(); return false; }

        int margin = Dp(4), rowHeight = Dp(48);
        // The root applies IME insets on newer Android versions, where the
        // visible display frame alone may not account for the keyboard.
        int safeTop = Math.Max(visible.Top, screen[1]);
        int safeBottom = Math.Min(visible.Bottom, screen[1] + _editor.Height);
        int safeLeft = Math.Max(visible.Left + margin, screen[0] + _editor.TotalPaddingLeft);
        int safeRight = Math.Min(visible.Right - margin, screen[0] + _editor.Width);
        int width = Math.Min(Dp(320), safeRight - safeLeft);
        int desired = Math.Min(_count, 5) * rowHeight + Dp(2);
        int below = Math.Max(0, safeBottom - bottom - margin);
        int above = Math.Max(0, top - safeTop - margin);
        bool downward = below >= desired || below >= above;
        int height = Math.Min(desired, downward ? below : above);
        if (width <= 0 || height < rowHeight) { Hide(); return false; }
        int x = Math.Clamp(caretX, safeLeft, safeRight - width);
        int y = downward ? bottom : top - height;
        // PopupWindow gravity is in window coordinates; convert measured screen coordinates.
        x -= screen[0] - window[0];
        y -= screen[1] - window[1];
        if (_window.IsShowing) _window.Update(x, y, width, height);
        else
        {
            _window.Width = width;
            _window.Height = height;
            _window.ShowAtLocation(_editor, GravityFlags.Top | GravityFlags.Left, x, y);
        }
        return _window.IsShowing;
    }

    internal void Move(int delta)
    {
        if (!IsShowing || _count == 0) return;
        _selected = Math.Clamp(_selected + delta, 0, _count - 1);
        PaintSelection();
        int top = _selected * Dp(48);
        if (top < _scroll.ScrollY) _scroll.ScrollTo(0, top);
        else if (top + Dp(48) > _scroll.ScrollY + _scroll.Height)
            _scroll.ScrollTo(0, top + Dp(48) - _scroll.Height);
    }

    private void PaintSelection()
    {
        for (int i = 0; i < _count; i++)
            _rows[i].Row.SetBackgroundColor(i == _selected ? SelectedColor : Ui.Row);
    }

    internal void Hide() { if (!_disposed && _window.IsShowing) _window.Dismiss(); }
    public void Dispose()
    {
        if (_disposed) return;
        Hide();
        _disposed = true;
        foreach (var row in _rows) row.Row.Click -= row.Click;
        _list.RemoveAllViews();
        _window.ContentView = null;
        _window.Dispose();
        _scroll.Dispose();
        _list.Dispose();
        _rows.Clear();
    }
}
