using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using ME.Core;
using ME01A1.Views;

namespace ME01A1;

[Activity(Label = "Meander Engine", MainLauncher = true, Exported = true,
    Theme = "@style/MeTheme", Icon = "@drawable/me_icon",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden)]
public sealed class MainActivity : Activity
{
    private EditorWorkspace? _workspace;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        try
        {
            var store = new ProjectStore(FilesDir!.AbsolutePath);
            _workspace = new EditorWorkspace(this, store,
                savedInstanceState?.GetString("panel"), savedInstanceState?.GetString("path"));
            Ui.Show(this, _workspace);
        }
        catch (Exception ex)
        {
            var panel = Ui.Vertical(this, true);
            panel.AddView(Ui.Label(this, $"初始化失败：{ex.Message}"));
            Ui.Show(this, panel);
        }
    }

    protected override void OnResume()
    {
        base.OnResume();
        _workspace?.Project.Refresh();
    }

    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);
        if (_workspace is null) return;
        outState.PutString("panel", _workspace.SelectedPanel);
        outState.PutString("path", _workspace.Project.CurrentPath);
    }

    public override void OnBackPressed()
    {
        if (_workspace is { SelectedPanel: "Project" } workspace && workspace.Project.CanGoUp)
            workspace.Project.Up();
        else if (_workspace is { SelectedPanel: not "Scene" }) _workspace.ShowPanel("Scene");
        else Finish();
    }
}
