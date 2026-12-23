using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Text;
using Android.Views;
using Android.Widget;
using ME.Core;

namespace ME01A1.Views;

internal sealed class ProjectPanelView : LinearLayout
{
    private readonly Activity _activity;
    private readonly ProjectStore _store;
    private readonly TextView _path;
    private readonly TextView _status;
    private readonly Button _back;
    private readonly ListView _list;
    private IReadOnlyList<ProjectEntry> _entries = Array.Empty<ProjectEntry>();
    public string CurrentPath { get; private set; }
    public bool CanGoUp => CurrentPath != _store.Root;

    public ProjectPanelView(Activity activity, ProjectStore store, string? initialPath = null) : base(activity)
    {
        _activity = activity;
        _store = store;
        CurrentPath = store.Root;
        if (initialPath is not null)
        {
            try { var path = store.Validate(initialPath); if (Directory.Exists(path)) CurrentPath = path; } catch (IOException) { }
        }
        Orientation = Orientation.Vertical;
        SetBackgroundColor(WorkspaceStyle.WorkArea);
        int p = Ui.Dp(activity, WorkspaceStyle.ContentPadding);
        _path = WorkspaceStyle.Label(activity, "", 13, WorkspaceStyle.Muted);
        _path.SetBackgroundColor(WorkspaceStyle.Path);
        _path.SetPadding(p, 0, p, 0);
        AddView(_path, new LayoutParams(-1, Ui.Dp(activity, WorkspaceStyle.PathHeight)));

        // The three buttons occupy one fixed-height row. The list alone receives vertical weight.
        var bar = Ui.Horizontal(activity);
        bar.SetBackgroundColor(WorkspaceStyle.Toolbar);
        int outer = Ui.Dp(activity, WorkspaceStyle.ToolbarHorizontalPadding);
        int gap = Ui.Dp(activity, WorkspaceStyle.ToolbarGap);
        bar.SetPadding(outer, Ui.Dp(activity, 5), outer, Ui.Dp(activity, 5));
        _back = WorkspaceStyle.Button(activity, "返回", Up);
        var backParams = new LayoutParams(0, -1, 0.56f) { RightMargin = gap };
        bar.AddView(_back, backParams);
        var folderParams = new LayoutParams(0, -1, 1.02f) { RightMargin = gap };
        bar.AddView(WorkspaceStyle.Button(activity, "+  新建文件夹", () => AskCreate(true)), folderParams);
        bar.AddView(WorkspaceStyle.Button(activity, "+  新建文件", () => AskCreate(false)), new LayoutParams(0, -1, 0.98f));
        AddView(bar, new LayoutParams(-1, Ui.Dp(activity, WorkspaceStyle.ToolbarHeight)));

        var workArea = new FrameLayout(activity);
        workArea.SetBackgroundColor(WorkspaceStyle.WorkArea);
        _list = new ListView(activity)
        {
            Divider = new ColorDrawable(WorkspaceStyle.Divider),
            DividerHeight = Math.Max(1, Ui.Dp(activity, 0.5f)),
            CacheColorHint = WorkspaceStyle.WorkArea
        };
        _list.SetBackgroundColor(WorkspaceStyle.WorkArea);
        _list.ItemClick += (_, e) =>
        {
            if (e.Position >= 0 && e.Position < _entries.Count) Open(_entries[e.Position]);
        };
        workArea.AddView(_list, new FrameLayout.LayoutParams(-1, -1));
        _status = WorkspaceStyle.Label(activity, "", 12, WorkspaceStyle.Muted);
        _status.SetPadding(p, 0, p, 0);
        _status.SetSingleLine(false);
        _status.Gravity = GravityFlags.Center;
        _status.Clickable = false;
        workArea.AddView(_status, new FrameLayout.LayoutParams(-1, -2, GravityFlags.Center));
        AddView(workArea, new LayoutParams(-1, 0, 1));
        Refresh();
    }

    public void Refresh()
    {
        try
        {
            _path.Text = _store.DisplayPath(CurrentPath).Replace("/", " / ");
            _back.Enabled = CurrentPath != _store.Root;
            _entries = _store.List(CurrentPath);
            _list.Adapter = new FileAdapter(_activity, _entries);
            _status.Text = _entries.Count == 0 ? "无内容" : $"{_entries.Count} 个项目";
            _status.Visibility = _entries.Count == 0 ? ViewStates.Visible : ViewStates.Gone;
            _list.ContentDescription = $"{_entries.Count} 个项目";
            _back.Alpha = _back.Enabled ? 1f : 0.5f;
        }
        catch (Exception ex)
        {
            _entries = Array.Empty<ProjectEntry>();
            _list.Adapter = new FileAdapter(_activity, _entries);
            _status.Text = $"读取目录失败：{ex.Message}";
            _status.Visibility = ViewStates.Visible;
            _list.ContentDescription = _status.Text;
        }
    }

    public void Up()
    {
        try { CurrentPath = _store.Parent(CurrentPath); Refresh(); }
        catch (Exception ex) { Ui.Alert(_activity, "返回失败", ex.Message); }
    }

    private void Open(ProjectEntry entry)
    {
        try
        {
            var path = _store.Validate(entry.Path);
            if (entry.IsDirectory)
            {
                if (!Directory.Exists(path)) { Refresh(); return; }
                CurrentPath = path;
                Refresh();
            }
            else if (ProjectStore.SupportsScript(path))
            {
                if (!File.Exists(path)) { Refresh(); return; }
                var intent = new Intent(_activity, typeof(ScriptEditorActivity));
                intent.PutExtra(ScriptEditorActivity.PathKey, path);
                _activity.StartActivity(intent);
            }
            else Ui.Alert(_activity, "提示", "此文件类型暂不支持编辑。");
        }
        catch (Exception ex) { Ui.Alert(_activity, "打开失败", ex.Message); }
    }

    private void AskCreate(bool folder)
    {
        var targetDirectory = CurrentPath;
        var input = new EditText(_activity) { Hint = folder ? "文件夹名称" : "文件名（默认 .mgs）" };
        input.SetSingleLine(true);
        var dialog = new AlertDialog.Builder(_activity)
            .SetTitle(folder ? "新建文件夹" : "新建文件")!
            .SetView(input)!
            .SetPositiveButton("创建", (_, _) =>
            {
                try { _store.Create(targetDirectory, input.Text ?? "", folder); Refresh(); }
                catch (Exception ex) { Ui.Alert(_activity, "创建失败", ex.Message); }
            })!
            .SetNegativeButton("取消", (_, _) => {})!
            .Create()!;
        dialog.Window?.SetSoftInputMode(SoftInput.StateAlwaysVisible);
        input.RequestFocus();
        dialog.Show();
    }

    private sealed class FileAdapter(Activity context, IReadOnlyList<ProjectEntry> entries) : BaseAdapter<ProjectEntry>
    {
        public override int Count => entries.Count;
        public override ProjectEntry this[int position] => entries[position];
        public override long GetItemId(int position) => position;
        public override View GetView(int position, View? convertView, ViewGroup? parent)
        {
            var row = convertView as FileRow ?? new FileRow(context);
            row.Bind(entries[position], position);
            return row;
        }
    }

    private sealed class FileRow : LinearLayout
    {
        private readonly ImageView _icon;
        private readonly TextView _name;
        private readonly TextView _arrow;

        public FileRow(Activity context) : base(context)
        {
            Orientation = Orientation.Horizontal;
            SetGravity(GravityFlags.CenterVertical);
            LayoutParameters = new AbsListView.LayoutParams(-1, Ui.Dp(context, WorkspaceStyle.FileRowHeight));
            int p = Ui.Dp(context, 14);
            SetPadding(p, 0, p, 0);

            _icon = new ImageView(context);
            _icon.SetScaleType(ImageView.ScaleType.FitCenter);
            _icon.ImportantForAccessibility = ImportantForAccessibility.No;
            AddView(_icon, new LayoutParams(Ui.Dp(context, 26), Ui.Dp(context, 21)) { RightMargin = Ui.Dp(context, 12) });

            _name = WorkspaceStyle.Label(context, "", 14, WorkspaceStyle.Text);
            AddView(_name, new LayoutParams(0, -1, 1));
            _arrow = WorkspaceStyle.Label(context, "›", 19, WorkspaceStyle.Version);
            _arrow.Gravity = GravityFlags.Center;
            _arrow.ImportantForAccessibility = ImportantForAccessibility.No;
            AddView(_arrow, new LayoutParams(Ui.Dp(context, 14), -1));
        }

        public void Bind(ProjectEntry entry, int position)
        {
            SetBackgroundColor(position % 2 == 0 ? WorkspaceStyle.Row : WorkspaceStyle.AlternateRow);
            _icon.SetImageResource(entry.IsDirectory ? Resource.Drawable.workspace_folder : Resource.Drawable.workspace_file);
            _name.Text = entry.Name;
            _arrow.Visibility = ViewStates.Visible;
            ContentDescription = (entry.IsDirectory ? "目录 " : "文件 ") + entry.Name;
        }
    }
}
