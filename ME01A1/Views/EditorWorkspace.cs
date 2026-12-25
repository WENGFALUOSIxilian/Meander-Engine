using Android.App;
using Android.Views;
using Android.Widget;
using ME.Core;

namespace ME01A1.Views;

internal sealed class EditorWorkspace : LinearLayout
{
    private readonly Dictionary<string, View> _panels = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Button> _buttons = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FrameLayout> _tabFrames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, View> _tabIndicators = new(StringComparer.Ordinal);
    private readonly FrameLayout _host;
    public ProjectPanelView Project { get; }
    public string SelectedPanel { get; private set; } = "Scene";

    public EditorWorkspace(Activity activity, ProjectStore store, string? selected, string? path) : base(activity)
    {
        Orientation = Orientation.Vertical;
        SetBackgroundColor(WorkspaceStyle.WorkArea);
        var header = Ui.Horizontal(activity);
        header.SetBackgroundColor(WorkspaceStyle.Header);
        int p = Ui.Dp(activity, WorkspaceStyle.ContentPadding);
        header.SetPadding(p, 0, p, 0);
        var title = WorkspaceStyle.Label(activity, "Meander Engine", 14, WorkspaceStyle.Text);
        header.AddView(title, new LayoutParams(0, -1, 1));
        header.AddView(WorkspaceStyle.Label(activity, "0.1.1A1", 12, WorkspaceStyle.Version),
            new LayoutParams(-2, -1));
        AddView(header, new LayoutParams(-1, Ui.Dp(activity, WorkspaceStyle.HeaderHeight)));

        var tabs = Ui.Horizontal(activity);
        tabs.SetBackgroundColor(WorkspaceStyle.Tabs);
        foreach (var (key, label) in new[] { ("Scene","场景"),("Project","项目"),("Inspector","检查器"),("Console","控制台") })
        {
            var frame = new FrameLayout(activity);
            var b = WorkspaceStyle.Button(activity, label, () => ShowPanel(key), tab: true);
            var indicator = new View(activity);
            indicator.SetBackgroundColor(WorkspaceStyle.Accent);
            frame.AddView(b, new FrameLayout.LayoutParams(-1, -1));
            frame.AddView(indicator, new FrameLayout.LayoutParams(-1, Ui.Dp(activity, 3.5f), GravityFlags.Bottom));
            _buttons.Add(key, b);
            _tabFrames.Add(key, frame);
            _tabIndicators.Add(key, indicator);
            tabs.AddView(frame, new LayoutParams(0, -1, 1));
        }
        AddView(tabs, new LayoutParams(-1, Ui.Dp(activity, WorkspaceStyle.TabsHeight)));
        _host = new FrameLayout(activity);
        _host.SetBackgroundColor(WorkspaceStyle.WorkArea);
        AddView(_host, new LayoutParams(-1, 0, 1));
        Project = new ProjectPanelView(activity, store, path);
        RegisterPanel("Scene", Placeholder(activity, "场景", "场景画布暂未实现"));
        RegisterPanel("Project", Project);
        RegisterPanel("Inspector", Placeholder(activity, "检查器", "未选择对象"));
        RegisterPanel("Console", Placeholder(activity, "控制台", "暂无运行日志"));
        ShowPanel(selected ?? "Scene");
    }

    public void RegisterPanel(string name, View panel)
    {
        _panels.Add(name, panel);
        panel.Visibility = ViewStates.Gone;
        _host.AddView(panel, new FrameLayout.LayoutParams(-1, -1));
    }

    public void ShowPanel(string name)
    {
        if (!_panels.TryGetValue(name, out var selected)) return;
        SelectedPanel = name;
        foreach (var (_, panel) in _panels)
            panel.Visibility = panel == selected ? ViewStates.Visible : ViewStates.Gone;
        foreach (var (key, button) in _buttons)
        {
            bool active = key == name;
            button.Selected = active;
            button.SetTextColor(active ? WorkspaceStyle.Text : WorkspaceStyle.Muted);
            _tabFrames[key].SetBackgroundColor(active ? WorkspaceStyle.SelectedTab : WorkspaceStyle.Tabs);
            _tabIndicators[key].Visibility = active ? ViewStates.Visible : ViewStates.Invisible;
        }
        if (name == "Project") Project.Refresh();
    }

    private static View Placeholder(Activity activity, string heading, string message)
    {
        var l = Ui.Vertical(activity, true);
        l.SetBackgroundColor(WorkspaceStyle.WorkArea);
        var blank = WorkspaceStyle.Label(activity, message, 14, WorkspaceStyle.Muted);
        blank.Gravity = GravityFlags.Center;
        l.AddView(blank, new LayoutParams(-1, 0, 1));
        return l;
    }
}
