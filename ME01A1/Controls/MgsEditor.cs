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
        TextChanged += (_, _) => Reindex();
        // Leave all input, newline, clipboard and undo behavior to native EditText.
        AddTextChangedListener(_highlighting);
        Reindex();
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
