using Android.Content;
using Android.Content.Res;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Text;
using Android.Views;
using Android.Widget;

namespace ME01A1.Views;

// Main workspace only. The script editor retains its existing Ui styles.
internal static class WorkspaceStyle
{
    public static readonly Color Header = Color.ParseColor("#1C1D20");
    public static readonly Color Tabs = Color.ParseColor("#2B2C30");
    public static readonly Color SelectedTab = Color.ParseColor("#343E48");
    public static readonly Color Accent = Color.ParseColor("#789DC4");
    public static readonly Color Path = Color.ParseColor("#202124");
    public static readonly Color Toolbar = Color.ParseColor("#2B2C30");
    public static readonly Color ButtonFill = Color.ParseColor("#35373B");
    public static readonly Color ButtonBorder = Color.ParseColor("#484A4E");
    public static readonly Color WorkArea = Color.ParseColor("#242528");
    public static readonly Color Row = Color.ParseColor("#28292C");
    public static readonly Color AlternateRow = Color.ParseColor("#252629");
    public static readonly Color Divider = Color.ParseColor("#38393C");
    public static readonly Color Text = Color.ParseColor("#CDCDCD");
    public static readonly Color Muted = Color.ParseColor("#A9A9A9");
    public static readonly Color Version = Color.ParseColor("#878787");
    public static readonly Color Folder = Color.ParseColor("#C2AD79");

    public const int HeaderHeight = 40;
    public const int TabsHeight = 45;
    public const int PathHeight = 38;
    public const int ToolbarHeight = 48;
    public const int FileRowHeight = 47;
    public const int ToolbarHorizontalPadding = 7;
    public const int ToolbarGap = 7;
    public const int ContentPadding = 12;

    public static TextView Label(Context c, string text, float sp, Color color)
    {
        var label = new TextView(c) { Text = text, TextSize = sp, Gravity = GravityFlags.CenterVertical };
        label.SetTextColor(color);
        label.SetSingleLine(true);
        label.Ellipsize = TextUtils.TruncateAt.End;
        return label;
    }

    private static GradientDrawable Rounded(Context c, Color fill, bool border, int radius)
    {
        var d = new GradientDrawable();
        d.SetColor(fill);
        d.SetCornerRadius(Ui.Dp(c, radius));
        if (border) d.SetStroke(Ui.Dp(c, 1), ButtonBorder);
        return d;
    }

    public static Drawable Pressable(Context c, Color fill, bool border = false, int radius = 0)
    {
        var background = Rounded(c, fill, border, radius);
        var mask = Rounded(c, Color.White, false, radius);
        return new RippleDrawable(ColorStateList.ValueOf(Color.Argb(28, 255, 255, 255)), background, mask);
    }

    public static Button Button(Context c, string title, Action action, bool tab = false)
    {
        var b = new Button(c)
        {
            Text = title, TextSize = 13, Gravity = GravityFlags.Center,
            BackgroundTintList = null, StateListAnimator = null
        };
        b.SetAllCaps(false);
        b.SetTextColor(tab ? Muted : Text);
        b.SetSingleLine(true);
        b.Ellipsize = TextUtils.TruncateAt.End;
        b.SetMinWidth(0);
        b.SetMinimumWidth(0);
        b.SetMinHeight(0);
        b.SetMinimumHeight(0);
        b.SetPadding(Ui.Dp(c, 3), 0, Ui.Dp(c, 3), 0);
        b.Background = Pressable(c, tab ? Color.Transparent : ButtonFill, !tab, tab ? 0 : 3);
        b.Click += (_, _) => action();
        return b;
    }
}
