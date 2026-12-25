using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Android.Widget;
using ME.Core;
using ME01A1.Controls;
using Android.Text;

namespace ME01A1.Views;

[Activity(Label = "Script Editor", Exported = false, Theme = "@style/MeTheme",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden,
    WindowSoftInputMode = SoftInput.AdjustResize)]
public sealed class ScriptEditorActivity : Activity
{
    internal const string PathKey = "script_path";
    private MgsEditor _editor = null!;
    private Button _save = null!;
    private TextView _status = null!;
    private ScriptDocument? _document;
    private bool _loading = true, _saving, _closing;
    private string _path = "";
    private bool Dirty => _document?.IsDirty(_editor.Text ?? "") == true;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        // Do not auto-open the keyboard before the file has been loaded.
        Window?.SetSoftInputMode(SoftInput.AdjustResize | SoftInput.StateAlwaysHidden);
        var root = Ui.Vertical(this, true);
        root.FocusableInTouchMode = true;

        var bar = Ui.Horizontal(this);
        bar.AddView(Ui.Button(this, "返回", RequestClose), new LinearLayout.LayoutParams(-2, -2));
        var name = Ui.Label(this, "", 18);
        name.SetSingleLine(true);
        name.Ellipsize = TextUtils.TruncateAt.End;
        bar.AddView(name, new LinearLayout.LayoutParams(0, -2, 1));
        _save = Ui.Button(this, "保存", () => _ = SaveAsync());
        _save.Enabled = false;
        bar.AddView(_save, new LinearLayout.LayoutParams(-2, -2));
        root.AddView(bar, new LinearLayout.LayoutParams(-1, -2));
        var pathLabel = Ui.Label(this, "", 12, true);
        root.AddView(pathLabel, new LinearLayout.LayoutParams(-1, -2));

        _editor = new MgsEditor(this) { Enabled = false };
        root.AddView(_editor, new LinearLayout.LayoutParams(-1, 0, 1));
        _status = Ui.Label(this, "加载中…", 12, true);
        root.AddView(_status, new LinearLayout.LayoutParams(-1, -2));
        _editor.TextChanged += (_, _) =>
        {
            if (_loading || _saving || _document is null) return;
            _status.Text = Dirty ? "已修改" : "未修改";
            UpdateState();
        };
        Ui.Show(this, root);
        root.RequestFocus();
        try
        {
            var store = new ProjectStore(FilesDir!.AbsolutePath);
            _path = store.Validate(Intent?.GetStringExtra(PathKey) ?? throw new IOException("未指定脚本。"));
            if (!ProjectStore.SupportsScript(_path)) throw new IOException("此文件类型暂不支持编辑。");
            name.Text = Path.GetFileName(_path);
            pathLabel.Text = store.DisplayPath(_path);
            _ = LoadAsync(savedInstanceState?.GetString("draft"), savedInstanceState?.GetInt("cursor") ?? 0);
        }
        catch (Exception ex)
        {
            _loading = false;
            _status.Text = $"加载失败：{ex.Message}";
        }
    }

    private async Task LoadAsync(string? draft, int cursor)
    {
        try
        {
            _document = await ScriptDocument.LoadAsync(_path);
            if (IsDestroyed || IsFinishing) return;
            _editor.Text = draft ?? _document.SavedText;
            _editor.SetSelection(Math.Clamp(cursor, 0, _editor.Text?.Length ?? 0));
            _status.Text = Dirty ? "已恢复未保存的修改" : "已加载";
        }
        catch (Exception ex) { if (!IsDestroyed) _status.Text = $"加载失败：{ex.Message}"; }
        finally
        {
            _loading = false;
            if (!IsDestroyed) UpdateState();
        }
    }

    private void UpdateState()
    {
        _save.Enabled = !_loading && !_saving && !_closing && Dirty;
        _editor.Enabled = !_loading && !_saving && _document is not null;
    }

    private async Task<bool> SaveAsync()
    {
        if (_loading || _saving || _document is null) return false;
        if (!Dirty) return true;
        _saving = true;
        _status.Text = "保存中…";
        UpdateState();
        string snapshot = _editor.Text ?? "";
        try
        {
            // Revalidate the path each time before committing the editor buffer.
            new ProjectStore(FilesDir!.AbsolutePath).Validate(_path);
            await _document.SaveAsync(snapshot);
            if (!IsDestroyed) _status.Text = "已保存";
            return true;
        }
        catch (Exception ex)
        {
            if (!IsDestroyed) _status.Text = $"保存失败：{ex.Message}";
            return false;
        }
        finally
        {
            _saving = false;
            if (!IsDestroyed) UpdateState();
        }
    }

    private void RequestClose()
    {
        if (_saving || _closing) return;
        if (!Dirty) { Finish(); return; }
        _closing = true;
        UpdateState();
        var dialog = new AlertDialog.Builder(this)
            .SetTitle("存在未保存的修改")!
            .SetPositiveButton("保存并返回", async (_, _) =>
            {
                if (await SaveAsync() && !IsDestroyed) Finish();
                else { _closing = false; if (!IsDestroyed) UpdateState(); }
            })!
            .SetNegativeButton("放弃修改", (_, _) => Finish())!
            .SetNeutralButton("取消", (_, _) => { _closing = false; UpdateState(); })!
            .Create()!;
        dialog.CancelEvent += (_, _) => { _closing = false; UpdateState(); };
        dialog.Show();
    }

    protected override void OnPause()
    {
        _editor.HideCompletion();
        base.OnPause();
    }

    public override void OnBackPressed() => RequestClose();

    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);
        if (_document is null) return;
        var draft = _editor.Text ?? "";
        // Avoid exceeding Android's Binder transaction limits. No write to the source.
        if (Dirty && draft.Length <= 100_000) outState.PutString("draft", draft);
        outState.PutInt("cursor", Math.Max(0, _editor.SelectionStart));
    }
}
