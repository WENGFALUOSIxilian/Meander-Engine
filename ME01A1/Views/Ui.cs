using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using Android.Util;

namespace ME01A1.Views;

internal static class Ui
{
    public static readonly Color Background = Color.ParseColor("#151A22");
    public static readonly Color Panel = Color.ParseColor("#202733");
    public static readonly Color Row = Color.ParseColor("#18202A");
    public static readonly Color Text = Color.ParseColor("#F0F2F5");
    public static readonly Color Muted = Color.ParseColor("#A1ADBE");
    public static readonly Color Accent = Color.ParseColor("#849FC2");
    public static int Dp(Context c, float dp) => (int)Math.Round(dp * c.Resources!.DisplayMetrics!.Density);
    public static LinearLayout Vertical(Context c, bool padded = false)
    {
        var l = new LinearLayout(c) { Orientation = Orientation.Vertical };
        l.SetBackgroundColor(Background);
        if (padded) { int p = Dp(c, 12); l.SetPadding(p, p, p, p); }
        return l;
    }
    public static LinearLayout Horizontal(Context c) { var l = new LinearLayout(c) { Orientation = Orientation.Horizontal }; l.SetGravity(GravityFlags.CenterVertical); return l; }
    public static TextView Label(Context c, string text, float size = 14, bool muted = false)
    {
        var v = new TextView(c) { Text = text, TextSize = size };
        v.SetTextColor(muted ? Muted : Text);
        return v;
    }
    public static Button Button(Context c, string title, Action action)
    {
        var b = new Button(c) { Text = title, TextSize = 14 };
        b.SetAllCaps(false);
        b.SetTextColor(Text);
        b.SetMinWidth(0);
        b.SetMinimumWidth(0);
        b.SetPadding(Dp(c, 8), 0, Dp(c, 8), 0);
        b.Click += (_, _) => action();
        return b;
    }
    public static void Alert(Activity a, string title, string message)
    {
        if (!a.IsFinishing) new AlertDialog.Builder(a).SetTitle(title)!.SetMessage(message)!.SetPositiveButton("确定", (_, _) => {})!.Show();
    }
    // Android 15+ edge-to-edge: apply actual window insets to the root, so the
    // system bars and IME don't conceal the tool bar or the editor status.
    public static void Show(Activity a, View content)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(30) && !OperatingSystem.IsAndroidVersionAtLeast(35)) a.Window?.SetDecorFitsSystemWindows(false);
        var host = new FrameLayout(a);
        host.SetBackgroundColor(Background);
        host.AddView(content, new FrameLayout.LayoutParams(-1, -1));
        a.SetContentView(host);
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            host.SetOnApplyWindowInsetsListener(new InsetListener());
            host.RequestApplyInsets();
        }
    }
    private sealed class InsetListener : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View v, WindowInsets insets)
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                var bars = insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
                var ime = insets.GetInsets(WindowInsets.Type.Ime());
                v.SetPadding(bars.Left, bars.Top, bars.Right, Math.Max(bars.Bottom, ime.Bottom));
            }
            return insets;
        }
    }
}
