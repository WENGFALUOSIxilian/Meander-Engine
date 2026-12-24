// Test-only interactive activity. Copy to temporary x86_64 checkout, not production.
// Starts the real ScriptEditorActivity; records text/caret/composition after native input.
// Setup commands only prepare cases; host must tap actual IME keys to test them.
using Android.App;
using Android.Content;
using Android.OS;
using Android.Text;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using ME.Core;
using ME01A1.Controls;
using ME01A1.Views;
using System.Text.Json;
using System.Text;

namespace ME01A1.Qa;

[Activity(Name="me.editor.ImeQaActivity", Exported=true, Label="ME IME QA")]
public sealed class MgsImeQaActivity : Activity, Application.IActivityLifecycleCallbacks
{
    private string _dir="";
    private MgsEditor? _editor;
    private string _last="";
    private bool _started;
    protected override void OnCreate(Bundle? state)
    {
        base.OnCreate(state);
        _dir=Path.Combine(FilesDir!.AbsolutePath,"ime-qa");
        Directory.CreateDirectory(_dir);
        foreach (string f in new[]{"state.json","command.txt","ack.txt"}) File.Delete(Path.Combine(_dir,f));
        SetContentView(new TextView(this){Text="ME IME QA"});
        Application!.RegisterActivityLifecycleCallbacks(this);
        var store=new ProjectStore(FilesDir!.AbsolutePath);
        string scripts=Path.Combine(store.Root,"Scripts"); Directory.CreateDirectory(scripts);
        string path=Path.Combine(scripts,"ImeQA.mgs");
        File.WriteAllText(path,"    txt Hello World",new UTF8Encoding(false));
        var intent=new Intent(this,typeof(ScriptEditorActivity));
        intent.PutExtra(ScriptEditorActivity.PathKey,path);
        StartActivity(intent);
    }
    private static IEnumerable<View> Views(View root)
    {
        yield return root;
        if(root is ViewGroup vg) for(int i=0;i<vg.ChildCount;i++)
            foreach(var child in Views(vg.GetChildAt(i)!)) yield return child;
    }
    public void OnActivityResumed(Activity a)
    {
        if(a is ScriptEditorActivity && !_started)
        {
            _started=true;
            _editor=Views(a.Window!.DecorView).OfType<MgsEditor>().Single();
            _=Loop(a);
        }
    }
    private async Task Loop(Activity a)
    {
        while(!a.IsDestroyed && !IsDestroyed && _editor is not null)
        {
            try
            {
                if(_editor.Enabled)
                {
                    var commandPath=Path.Combine(_dir,"command.txt");
                    if(File.Exists(commandPath))
                    {
                        var parts=File.ReadAllText(commandPath).Split('|');
                        File.Delete(commandPath);
                        var imm=(InputMethodManager)a.GetSystemService(InputMethodService)!;
                        if(parts[0]=="setup")
                        {
                            _editor.ClearFocus();
                            _editor.Text=Encoding.UTF8.GetString(Convert.FromBase64String(parts[1]));
                            _editor.RequestFocus();
                            _editor.SetSelection(int.Parse(parts[2]),int.Parse(parts[3]));
                            imm.RestartInput(_editor);
                            imm.ShowSoftInput(_editor,ShowFlags.Implicit);
                        }
                        else if(parts[0]=="select")
                        {
                            _editor.RequestFocus();
                            _editor.SetSelection(int.Parse(parts[1]),int.Parse(parts[2]));
                        }
                        else if(parts[0]=="paste")
                        {
                            var clip=(Android.Content.ClipboardManager)a.GetSystemService(ClipboardService)!;
                            clip.PrimaryClip=ClipData.NewPlainText("",Encoding.UTF8.GetString(Convert.FromBase64String(parts[1])));
                            _editor.OnTextContextMenuItem(Android.Resource.Id.Paste);
                        }
                        File.WriteAllText(Path.Combine(_dir,"ack.txt"),parts[0]);
                    }
                    var editable=_editor.EditableText!;
                    string snapshot=JsonSerializer.Serialize(new { text=_editor.Text,start=_editor.SelectionStart,end=_editor.SelectionEnd,
                        composingStart=BaseInputConnection.GetComposingSpanStart(editable),
                        composingEnd=BaseInputConnection.GetComposingSpanEnd(editable),focused=_editor.HasFocus,
                        scrollX=_editor.ScrollX,scrollY=_editor.ScrollY,layoutLines=_editor.Layout?.LineCount,
                        caretX=_editor.Layout?.GetPrimaryHorizontal(Math.Max(0,_editor.SelectionStart)),
                        viewportWidth=_editor.Width-_editor.CompoundPaddingLeft-_editor.CompoundPaddingRight });
                    if(snapshot!=_last)
                    {
                        _last=snapshot;
                        File.WriteAllText(Path.Combine(_dir,"state.tmp"),snapshot);
                        File.Move(Path.Combine(_dir,"state.tmp"),Path.Combine(_dir,"state.json"),true);
                    }
                }
            } catch(Exception ex) { Android.Util.Log.Error("ME-IME-QA",ex.ToString()); }
            await Task.Delay(350);
        }
    }
    public void OnActivityCreated(Activity a,Bundle? b){}
    public void OnActivityDestroyed(Activity a){}
    public void OnActivityPaused(Activity a){}
    public void OnActivitySaveInstanceState(Activity a,Bundle b){}
    public void OnActivityStarted(Activity a){}
    public void OnActivityStopped(Activity a){}
}
