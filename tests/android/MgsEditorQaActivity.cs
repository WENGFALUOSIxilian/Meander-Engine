// Test-only Android activity runner. Copy to a temporary app checkout before building x86_64.
// Never compile this file into the distributable ARM64 APK.
using Android.App;
using Android.Content;
using Android.Graphics;
using Android.OS;
using Android.Text;
using Android.Text.Style;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using ME.Core;
using ME01A1.Controls;
using ME01A1.Views;
using Stopwatch = System.Diagnostics.Stopwatch;
using Path = System.IO.Path;
using System.Text;

namespace ME01A1.Qa;

[Activity(Name = "me.editor.QaLauncherActivity", Exported = true, Label = "ME editor QA")]
public sealed class MgsEditorQaActivity : Activity
{
    private string _dir = "";
    private int _pass, _fail;
    private ScriptEditorActivity _activity = null!;
    private MgsEditor _editor = null!;
    private string _path = "";
    private Activity? _latestActivity;
    private Lifecycle? _callback;

    private sealed class Lifecycle(MgsEditorQaActivity owner) : Java.Lang.Object, Application.IActivityLifecycleCallbacks
    {
        public void OnActivityCreated(Activity activity, Bundle? savedInstanceState) { }
        public void OnActivityDestroyed(Activity activity) { }
        public void OnActivityPaused(Activity activity) { }
        public void OnActivityResumed(Activity activity) { Volatile.Write(ref owner._latestActivity, activity); }
        public void OnActivitySaveInstanceState(Activity activity, Bundle outState) { }
        public void OnActivityStarted(Activity activity) { }
        public void OnActivityStopped(Activity activity) { }
    }

    protected override void OnCreate(Bundle? arguments)
    {
        base.OnCreate(arguments);
        _callback = new Lifecycle(this);
        Application!.RegisterActivityLifecycleCallbacks(_callback);
        SetContentView(new TextView(this) { Text = "ME 编辑器测试启动中…" });
        _ = Task.Run(AllTests);
    }

    private void AllTests()
    {
        try
        {
            _dir = Path.Combine(FilesDir!.AbsolutePath, "editor-qa");
            Directory.CreateDirectory(_dir);
            File.WriteAllText(Path.Combine(_dir,"qa.log"),"Test-only Android activity runner on actual app views\n");
            foreach(var stale in new[]{"summary.txt","shot-request.txt","shot-ack.txt"})
                File.Delete(Path.Combine(_dir,stale));
            var store = new ProjectStore(FilesDir!.AbsolutePath);
            string scripts = Path.Combine(store.Root,"Scripts");
            Directory.CreateDirectory(scripts);
            _path = Path.Combine(scripts,"EditorQA.mgs");
            File.WriteAllText(_path, Sample, new UTF8Encoding(false));
            Open();
            Run("all specified native span categories and syntax positions", Highlight);
            Run("live update, deletion, selection replacement and unchanged foreign span", LiveEdit);
            Run("Chinese IME protocol composition and commit, caret and selection", Compose);
            Run("native newline at beginning, middle, end; no auto-indent", PlainEnter);
            Run("native hardware Enter, undo and redo", HardwareUndo);
            Run("IME Enter while composition active and composition completion", CompositionEnter);
            Run("IME composing word and newline in one commit", CompoundEnter);
            Run("focused native newline and consecutive Enter without injected whitespace", NativeFallback);
            Run("ordinary multiline commit and newline-only clipboard paste", NoExtraIndent);
            Run("actual multiline clipboard paste has no injected whitespace", Paste);
            foreach(int rows in new[]{100,500,1000})
            {
                int n = rows;
                Run($"{n} logical lines, no soft wrapping, edit and incremental far span", () => LongText(n));
            }
            Run("100/500/1000 characters per line, caret reveal, native editing and no wrap", HorizontalLines);
            Run("1000-line local mutation reuse and measured highlighter cost", MeasureLocalEdit);
            Run("rapid native scroll and metric-neutral paint spans", Scroll);
            Run("save disk bytes, close and reopen actual ScriptEditorActivity", SaveReopen);
            Run("project panel native navigation and creation of file/folder", ProjectRegression);
        }
        catch(Exception e) { _fail++; Log("FATAL "+e); }
        Log($"SUMMARY: {_pass} passed; {_fail} failed");
        File.WriteAllText(Path.Combine(_dir,"summary.txt"),$"{_pass} passed; {_fail} failed");
    }

    private const string Sample = "label P1\nnumber 日期 = 2026\ntxt 今天是{日期}年\nchoose 继续->P2\njump end\n\nlabel P2\ntxt Hello World\njump end";
    private void Log(string s)
    {
        Android.Util.Log.Info("ME-EDITOR-QA",s);
        if(!string.IsNullOrEmpty(_dir)) File.AppendAllText(Path.Combine(_dir,"qa.log"),s+"\n");

    }

    private void Run(string name, Action test)
    {
        try { test(); _pass++; Log("PASS "+name); }
        catch(Exception e) { _fail++; Log("FAIL "+name+" : "+e); }
    }

    private static void Assert(bool condition,string name)
    { if(!condition) throw new InvalidOperationException(name); }
    private static void Equal<T>(T actual,T expected,string name)
    {
        if(!EqualityComparer<T>.Default.Equals(actual,expected))
            throw new InvalidOperationException($"{name}: expected [{expected}], actual [{actual}]");
    }

    private void Main(Action action)
    {
        Exception? exception=null;
        using var done = new ManualResetEventSlim();
        RunOnUiThread(()=>{try{action();}catch(Exception e){exception=e;}finally{done.Set();}});
        if(!done.Wait(TimeSpan.FromMinutes(3))) throw new TimeoutException("Android UI action");
        if(exception is not null) throw exception;
    }
    private T Main<T>(Func<T> action)
    {
        T result=default!; Main(()=>{result=action();}); return result;
    }
    private void Idle() { Main(()=>{}); Thread.Sleep(900); Main(()=>{}); }
    private void Until(Func<bool> condition,string name)
    {
        for(int i=0;i<100;i++) { if(Main(condition)) return; Thread.Sleep(500); }
        throw new TimeoutException(name);
    }

    private static IEnumerable<View> Views(View root)
    {
        yield return root;
        if(root is ViewGroup group)
            for(int i=0;i<group.ChildCount;i++)
                if(group.GetChildAt(i) is View child)
                    foreach(var nested in Views(child)) yield return nested;
    }

    private void Open()
    {
        var intent = new Intent(this,typeof(ScriptEditorActivity));
        intent.PutExtra(ScriptEditorActivity.PathKey,_path);
        intent.AddFlags(ActivityFlags.NewTask);
        _activity=Launch<ScriptEditorActivity>(intent);
        _editor=Main(()=>Views(_activity.Window!.DecorView).OfType<MgsEditor>().Single());
        Until(()=>_editor.Enabled,"wait for ScriptEditorActivity file load");
        Idle();
    }

    private T Launch<T>(Intent intent) where T:Activity
    {
        Volatile.Write(ref _latestActivity,null);
        Main(()=>StartActivity(intent));
        Until(()=>Volatile.Read(ref _latestActivity) is T,"launch "+typeof(T).Name);
        return (T)Volatile.Read(ref _latestActivity)!;
    }

    private void Text(string s)
    {
        Main(()=>{_editor.Text=s;_editor.SetSelection(0);});
        Idle();
    }

    private IEditable Editable => _editor.EditableText!;
    private MgsHighlightSpan[] Spans(int start,int end)
        => Editable.GetSpans(start,end,Java.Lang.Class.FromType(typeof(ForegroundColorSpan)))!
            .OfType<MgsHighlightSpan>().ToArray();

    private void Role(string text, string token, Color color, int offset=0)
    {
        int i=text.IndexOf(token,offset,StringComparison.Ordinal);
        Assert(i>=0,"find token "+token);
        var s=Spans(i,i+token.Length).SingleOrDefault(s=>Editable.GetSpanStart(s)==i && Editable.GetSpanEnd(s)==i+token.Length);
        Assert(s is not null,"native span range "+token);
        Equal(s!.ForegroundColor,color,"native color "+token);
    }
    private IInputConnection Connection()
    {
        _editor.RequestFocus();
        return _editor.OnCreateInputConnection(new EditorInfo())!;
    }

    private void Shot(string name)
    {
        Idle();
        // Host captures the real display with adb screencap; no rendering to a
        // fabricated bitmap. The debug-only runner waits for that acknowledgement.
        string ack=Path.Combine(_dir,"shot-ack.txt");
        string request=Path.Combine(_dir,"shot-request.txt");
        File.Delete(ack);
        File.WriteAllText(request,name);
        for(int i=0;i<180;i++)
        {
            if(File.Exists(ack))
            {
                string answer=File.ReadAllText(ack).Trim();
                if(answer==name){File.Delete(request);File.Delete(ack);return;}
                if(answer=="FAIL:"+name) throw new InvalidOperationException("actual screenshot acquisition failed: "+name);
            }
            Thread.Sleep(1000);
        }
        throw new TimeoutException("host screenshot acknowledgement: "+name);
    }

    private void Highlight()
    {
        Text(Sample);
        Main(()=>{
            Role(Sample,"label",MgsPalette.Flow);
            Role(Sample,"P1",MgsPalette.Node);
            Role(Sample,"number",MgsPalette.Instruction);
            Role(Sample,"日期",MgsPalette.Variable);
            Role(Sample,"=",MgsPalette.Default);
            Role(Sample,"2026",MgsPalette.Number);
            Role(Sample,"txt",MgsPalette.Instruction);
            Role(Sample,"今天是",MgsPalette.Narrative);
            Role(Sample,"{日期}",MgsPalette.Variable);
            Role(Sample,"年",MgsPalette.Narrative);
            Role(Sample,"choose",MgsPalette.Flow);
            Role(Sample,"继续",MgsPalette.Narrative);
            Role(Sample,"->",MgsPalette.Default);
            Role(Sample,"P2",MgsPalette.Node);
            Role(Sample,"jump",MgsPalette.Flow);
            Role(Sample,"end",MgsPalette.Node);
            Role(Sample,"Hello World",MgsPalette.Narrative);
            Equal(_editor.Text,Sample,"highlight does not alter original");
        });
        Shot("01-syntax-highlighting");
        Text("txt label choose jump number 2026 = ->\nnumber 日期 2026\nunknown txt");
        Main(()=>{
            Role(_editor.Text!,"label choose jump number 2026 = ->",MgsPalette.Narrative);
            int oldValue=_editor.Text!.LastIndexOf("2026",StringComparison.Ordinal);
            Assert(!Spans(oldValue,oldValue+4).Any(s=>Editable.GetSpanStart(s)==oldValue),"obsolete numeric syntax not highlighted");
            Assert(Spans(_editor.Text!.IndexOf("unknown",StringComparison.Ordinal),_editor.Text!.Length).Length==0,"unknown stays plain");
        });
    }

    private void LiveEdit()
    {
        Text("txt label P1\nnumber 日期 = 2026\nlabel P2");
        Main(()=>{
            int last=_editor.Text!.LastIndexOf("P2",StringComparison.Ordinal);
            var far=Spans(last,last+2).Single();
            var foreign=new Android.Text.Style.UnderlineSpan();
            Editable.SetSpan(foreign,last,last+2,SpanTypes.ExclusiveExclusive);
            var c=Connection();
            _editor.SetSelection(0,3);
            c.CommitText(new Java.Lang.String("label"),1);
            Equal(_editor.Text,"label label P1\nnumber 日期 = 2026\nlabel P2","replacement raw text");
            Equal(_editor.SelectionStart,5,"selection after commit");
            Role(_editor.Text!,"label",MgsPalette.Flow);
            int p=_editor.Text!.IndexOf("2026",StringComparison.Ordinal);
            _editor.SetSelection(p+4);
            c.DeleteSurroundingText(1,0);
            Role(_editor.Text!,"202",MgsPalette.Number);
            last=_editor.Text!.LastIndexOf("P2",StringComparison.Ordinal);
            Assert(Spans(last,last+2).Any(s=>s.Equals(far)),"untouched line retains span identity");
            Assert(Editable.GetSpanStart(foreign)==last,"foreign span survives");
            Editable.RemoveSpan(foreign);
        });
    }

    private void Compose()
    {
        Text("txt {}");
        Main(()=>{
            var c=Connection();
            _editor.SetSelection(5);
            c.SetComposingText(new Java.Lang.String("日"),1);
            Equal(_editor.Text,"txt {日}","Chinese composing text");
            Equal(BaseInputConnection.GetComposingSpanStart(Editable),5,"composition start preserved");
            Equal(BaseInputConnection.GetComposingSpanEnd(Editable),6,"composition end preserved");
            c.SetComposingText(new Java.Lang.String("日期"),1);
            Equal(_editor.Text,"txt {日期}","updated composition");
            Equal(BaseInputConnection.GetComposingSpanStart(Editable),5,"composition still present");
            Equal(BaseInputConnection.GetComposingSpanEnd(Editable),7,"composition end");
            Equal(_editor.SelectionStart,7,"caret during composition");
            Role(_editor.Text!,"{日期}",MgsPalette.Variable);
            c.CommitText(new Java.Lang.String("日期"),1);
            Equal(_editor.Text,"txt {日期}","committed Chinese");
            Equal(BaseInputConnection.GetComposingSpanStart(Editable),-1,"composition finished");
            _editor.SetSelection(5,7);
            c.CommitText(new Java.Lang.String("变量"),1);
            Equal(_editor.Text,"txt {变量}","Chinese selected replacement");
            Equal(_editor.SelectionStart,7,"selection replacement caret");
            Role(_editor.Text!,"{变量}",MgsPalette.Variable);
        });
    }

    private void PlainEnterCase(string initial,int caret,string expected,int newCaret)
    {
        Text(initial);
        Main(()=>{
            var c=Connection();
            _editor.SetSelection(caret);
            Assert(c.CommitText(new Java.Lang.String("\n"),1),"IME enter");
            Equal(_editor.Text,expected,"plain newline exact bytes");
            Equal(_editor.SelectionStart,newCaret,"caret after enter");
        });
    }
    private void PlainEnter()
    {
        PlainEnterCase("    txt Hello",13,"    txt Hello\n",14);
        PlainEnterCase("    txt Hello",0,"\n    txt Hello",1);
        PlainEnterCase("    txt Hello",2,"  \n  txt Hello",3);
        PlainEnterCase("    txt Hello",8,"    txt \nHello",9);
        PlainEnterCase("\t  txt Hello",12,"\t  txt Hello\n",13);
        PlainEnterCase("label P1",8,"label P1\n",9);
        Text("label P1\n    txt Hello");
        Main(()=>{
            _editor.SetSelection(_editor.Text!.Length);
            var c=Connection();
            c.CommitText(new Java.Lang.String("\n"),1);
            c.CommitText(new Java.Lang.String("txt Next"),1);
            Equal(_editor.Text,"label P1\n    txt Hello\ntxt Next","typed after plain newline");
            c.CommitText(new Java.Lang.String("\n"),1);
            c.CommitText(new Java.Lang.String("    txt Manual"),1);
            Equal(_editor.Text,"label P1\n    txt Hello\ntxt Next\n    txt Manual","manual indent retained");
        });
        Shot("02-native-newline");
    }

    private void CompositionEnter()
    {
        Text("    txt Hello ");
        Main(()=>{
            var c=Connection(); _editor.SetSelection(_editor.Text!.Length);
            c.SetComposingText(new Java.Lang.String("中文"),1);
            Equal(_editor.Text,"    txt Hello 中文","compose text untouched");
            Assert(BaseInputConnection.GetComposingSpanStart(Editable)>=0,"composition present");
            c.CommitText(new Java.Lang.String("\n"),1);
            Equal(_editor.Text,"    txt Hello \n","native commit replaces active composition without adding spaces");
            Equal(_editor.SelectionStart,15,"caret after native commit");
            Equal(BaseInputConnection.GetComposingSpanStart(Editable),-1,"native composition cleared");
        });
        Text("    txt Hello ");
        Main(()=>{
            var c=Connection(); _editor.SetSelection(_editor.Text!.Length);
            c.SetComposingText(new Java.Lang.String("中文"),1);
            c.CommitText(new Java.Lang.String("中文"),1);
            c.CommitText(new Java.Lang.String("\n"),1);
            Equal(_editor.Text,"    txt Hello 中文\n","committed Chinese preserved");
            Equal(_editor.SelectionStart,17,"caret after Chinese newline");
        });
        Text("    txt Hello");
        Main(()=>{
            var c=Connection(); _editor.SetSelection(_editor.Text!.Length);
            c.SetComposingText(new Java.Lang.String("\n"),1);
            Equal(_editor.Text,"    txt Hello\n","composition itself not indented");
            Assert(BaseInputConnection.GetComposingSpanStart(Editable)>=0,"newline composition preserved");
            c.FinishComposingText();
        });
    }

    private void CompoundEnter()
    {
        Text("    txt Hello ");
        Main(()=>{
            var c=Connection();_editor.SetSelection(_editor.Text!.Length);
            c.SetComposingText(new Java.Lang.String("World"),1);
            Equal(_editor.Text,"    txt Hello World","English composing word");
            c.CommitText(new Java.Lang.String("World\n"),1);
            Equal(_editor.Text,"    txt Hello World\n","compound commit exact native bytes");
            Equal(_editor.SelectionStart,20,"compound caret");
            Equal(BaseInputConnection.GetComposingSpanStart(Editable),-1,"composition finished natively");
        });
    }

    private void NativeFallback()
    {
        Text("    txt Hello World");
        Main(()=>{
            _editor.RequestFocus();_editor.SetSelection(_editor.Text!.Length);
            Editable.Insert(_editor.SelectionStart,new Java.Lang.String("\n"));
            Equal(_editor.Text,"    txt Hello World\n","committed native LF without wrapper");
            _editor.SetSelection(_editor.Text!.Length);
            var c=Connection();
            c.CommitText(new Java.Lang.String("\n"),1);
            c.CommitText(new Java.Lang.String("\n"),1);
            Equal(_editor.Text,"    txt Hello World\n\n\n","consecutive newline exact");
            Equal(_editor.SelectionStart,22,"consecutive caret");
        });
    }

    private void NoExtraIndent()
    {
        Text("    txt Hello");
        Main(()=>{
            var c=Connection();_editor.SetSelection(_editor.Text!.Length);
            string payload="line1\nline2\n";
            c.CommitText(new Java.Lang.String(payload),1);
            Equal(_editor.Text,"    txt Hello"+payload,"IME multiline commit exact");
        });
        Text("    txt Hello");
        Main(()=>{
            var c=Connection();_editor.SetSelection(_editor.Text!.Length);
            var clip=(Android.Content.ClipboardManager)_activity.GetSystemService(Context.ClipboardService)!;
            clip.PrimaryClip=ClipData.NewPlainText("","\n");
            Assert(_editor.OnTextContextMenuItem(Android.Resource.Id.Paste),"native single LF clipboard paste");
            Equal(_editor.Text,"    txt Hello\n","clipboard LF not auto-indented");
        });
    }

    private void HardwareUndo()
    {
        Text("    txt Hello");
        Main(()=>{_editor.RequestFocus();_editor.SetSelection(_editor.Text!.Length);});
        Main(()=>{
            _editor.DispatchKeyEvent(new KeyEvent(KeyEventActions.Down,Keycode.Enter));
            _editor.DispatchKeyEvent(new KeyEvent(KeyEventActions.Up,Keycode.Enter));
        });
        Idle();
        Main(()=>{
            Equal(_editor.Text,"    txt Hello\n","hardware enter");
            Equal(_editor.SelectionStart,14,"hardware caret");
            int undo=_editor.Resources!.GetIdentifier("undo","id","android");
            int redo=_editor.Resources.GetIdentifier("redo","id","android");
            Assert(undo!=0 && redo!=0,"platform undo/redo IDs");
            Assert(_editor.OnTextContextMenuItem(undo),"native undo action");
            Equal(_editor.Text,"    txt Hello","native undo one enter");
            Assert(_editor.OnTextContextMenuItem(redo),"native redo action");
            Equal(_editor.Text,"    txt Hello\n","native redo exact newline");
        });
    }

    private void Paste()
    {
        Text("    txt Hello");
        Main(()=>{
            var c=Connection();_editor.SetSelection(_editor.Text!.Length);
            string payload="\nlabel P2\n  txt pasted";
            var clipboard=(Android.Content.ClipboardManager)_activity.GetSystemService(Context.ClipboardService)!;
            clipboard.PrimaryClip=ClipData.NewPlainText("",payload);
            Assert(_editor.OnTextContextMenuItem(Android.Resource.Id.Paste),"native clipboard paste");
            Equal(_editor.Text,"    txt Hello"+payload,"multiline paste exact bytes");
            Role(_editor.Text!,"P2",MgsPalette.Node);
            c.CommitText(new Java.Lang.String("\n"),1);
            Equal(_editor.Text,"    txt Hello"+payload+"\n","plain Enter after paste preserves exact bytes");
        });
    }

    private string LongSample(int rows) => string.Join("\n",Enumerable.Range(1,rows).Select(i=>
        i%20==0 ? $"txt 第{i:0000}行 "+string.Concat(Enumerable.Repeat("横向滚动测试 {日期} ",8))
        : $"txt 第{i:0000}行 {{日期}}"));

    private void LongText(int rows)
    {
        string text=LongSample(rows);
        var timer=Stopwatch.StartNew(); Text(text);timer.Stop();
        Log($"MEASURE {rows} rows initial load incl idle {timer.ElapsedMilliseconds}ms on software emulator");
        Main(()=>{
            var layout=_editor.Layout!;
            Equal(layout.LineCount,rows,"one native row per logical line");
            var index=(LineIndex)typeof(MgsEditor).GetField("_index",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(_editor)!;
            Equal(index.LineCount,rows,"logical line count");
            int numbered=0;int baseline=-1;
            for(int i=0;i<layout.LineCount;i++)
            {
                Assert(layout.GetLineBaseline(i)>baseline,"increasing native visual baselines");
                baseline=layout.GetLineBaseline(i);
                int line=index.NumberAtStart(layout.GetLineStart(i));
                if(line>0){numbered++;Equal(line,numbered,"logical line marker");}
            }
            Equal(numbered,rows,"exact logical numbering without wraps");
            int last=text.LastIndexOf("{日期}",StringComparison.Ordinal);
            var far=Spans(last,last+4).Single();
            var c=Connection();_editor.SetSelection(4);
            var edit=Stopwatch.StartNew();
            c.CommitText(new Java.Lang.String("X"),1);edit.Stop();
            Log($"MEASURE {rows} rows single native edit {edit.ElapsedMilliseconds}ms, far span retained");
            Equal(_editor.Text,text.Insert(4,"X"),"large file edit exact");
            Assert(Spans(last+1,last+5).Any(s=>s.Equals(far)),"unaffected far span identity retained");
            _editor.SetSelection(_editor.Text!.Length);
            _editor.BringPointIntoView(_editor.Text.Length);
            _editor.ScrollTo(0,Math.Max(0,_editor.Layout!.Height+_editor.TotalPaddingTop+_editor.TotalPaddingBottom-_editor.Height));
            _editor.Invalidate();
        });
        Shot($"03-long-{rows}-lines");
    }

    private void AssertCaretVisible()
    {
        var layout = _editor.Layout!;
        int line = layout.GetLineForOffset(_editor.SelectionStart);
        float x = layout.GetPrimaryHorizontal(_editor.SelectionStart);
        int width = _editor.Width - _editor.CompoundPaddingLeft - _editor.CompoundPaddingRight;
        Assert(x >= _editor.ScrollX - 2 && x <= _editor.ScrollX + width + 2,
            $"horizontal caret visible: x={x}, scroll={_editor.ScrollX}, width={width}, line={line}");
    }

    private void HorizontalLines()
    {
        foreach(int count in new[]{100,500,1000})
        {
            Text("");
            string value = new string('X',count);
            Main(()=>{
                var c=Connection();
                Assert(c.CommitText(new Java.Lang.String(value),1),"IME commit long line");
                Equal(_editor.Text,value,"full input preserved");
                Equal(_editor.SelectionStart,count,"caret after input");
            });
            Idle();
            Main(()=>{
                Equal(_editor.Layout!.LineCount,1,"native row count");
                Assert(_editor.ScrollX>0,"automatically panned to long-line caret");
                AssertCaretVisible();
                Log($"MEASURE {count} characters: lines={_editor.Layout.LineCount}; scrollX={_editor.ScrollX}");
            });
            if(count==1000) Shot("08-long-1000-char-end");
            Main(()=>{
                var c=Connection();
                Assert(c.CommitText(new Java.Lang.String("\n"),1),"native newline");
                Equal(_editor.Text,value+"\n","only newline inserted");
            });
            Idle();
            Main(()=>{
                Equal(_editor.Layout!.LineCount,2,"actual LF creates row");
                AssertCaretVisible();
                var c=Connection();
                c.CommitText(new Java.Lang.String("短行"),1);
                Equal(_editor.Text,value+"\n短行","long and short line mixed");
                _editor.SetSelection(count-10,count);
                Assert(_editor.OnTextContextMenuItem(Android.Resource.Id.Copy),"native selected copy");
                _editor.SetSelection(_editor.Text!.Length);
                Assert(_editor.OnTextContextMenuItem(Android.Resource.Id.Paste),"native selected paste");
                Equal(_editor.Text,value+"\n短行"+new string('X',10),"exact selected paste");
                c.DeleteSurroundingText(10,0);
                Equal(_editor.Text,value+"\n短行","delete copied chars");
            });
            Idle();
        }
        Text("txt "+new string('A',1000)+"\nshort\n"+new string('B',500));
        Main(()=>{
            var c=Connection(); _editor.SetSelection(504);
            c.CommitText(new Java.Lang.String("中"),1);
        });
        Idle();
        Main(()=>{
            Equal(_editor.Layout!.LineCount,3,"mixed row count");
            AssertCaretVisible();
            var c=Connection();c.DeleteSurroundingText(1,0);
        });
        Idle(); Main(AssertCaretVisible);
        Shot("09-mixed-long-short");
    }

    private sealed class TimedWatcher(MgsHighlighting inner) : Java.Lang.Object, ITextWatcher
    {
        internal double LastMilliseconds;
        public void BeforeTextChanged(Java.Lang.ICharSequence? s,int start,int count,int after) => inner.BeforeTextChanged(s,start,count,after);
        public void OnTextChanged(Java.Lang.ICharSequence? s,int start,int before,int count) => inner.OnTextChanged(s,start,before,count);
        public void AfterTextChanged(IEditable? s)
        {
            var timer=Stopwatch.StartNew();inner.AfterTextChanged(s);timer.Stop();LastMilliseconds=timer.Elapsed.TotalMilliseconds;
        }
    }

    private void MeasureLocalEdit()
    {
        if (Main(()=>_editor.Text!.Count(c=>c=='\n')) != 999)
            Text(LongSample(1000));
        Main(()=>{
            var highlighter=(MgsHighlighting)typeof(MgsEditor).GetField("_highlighting",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(_editor)!;
            var measured=new TimedWatcher(highlighter);
            _editor.RemoveTextChangedListener(highlighter);
            _editor.AddTextChangedListener(measured);
            var c=Connection();
            var current=Spans(4,6).Single(span=>span.ForegroundColor==MgsPalette.Narrative);
            var with=new List<double>(); var watcher=new List<double>(); var without=new List<double>();
            try
            {
                for(int i=0;i<3;i++)
                {
                    _editor.SetSelection(5);
                    var timer=Stopwatch.StartNew();c.CommitText(new Java.Lang.String("X"),1);timer.Stop();
                    with.Add(timer.Elapsed.TotalMilliseconds);watcher.Add(measured.LastMilliseconds);
                    Assert(Spans(4,6).Any(span=>span.Equals(current)),"same logical paint span retained within narrative");
                }
                _editor.RemoveTextChangedListener(measured);
                // Same native editor, same 1000-line layout and all existing spans, existing
                // line-index/status listeners intact; only our highlighter disabled for comparison.
                for(int i=0;i<3;i++)
                {
                    _editor.SetSelection(5);
                    var timer=Stopwatch.StartNew();c.CommitText(new Java.Lang.String("X"),1);timer.Stop();
                    without.Add(timer.Elapsed.TotalMilliseconds);
                }
                Log("MEASURE 1000 lines with highlighter (ms): "+string.Join(", ",with.Select(x=>x.ToString("F1",System.Globalization.CultureInfo.InvariantCulture))));
                Log("MEASURE 1000 lines highlighter callback only (ms): "+string.Join(", ",watcher.Select(x=>x.ToString("F1",System.Globalization.CultureInfo.InvariantCulture))));
                Log("MEASURE 1000 lines same view without highlighter callback (ms): "+string.Join(", ",without.Select(x=>x.ToString("F1",System.Globalization.CultureInfo.InvariantCulture))));
            }
            finally
            {
                _editor.RemoveTextChangedListener(measured);
                _editor.AddTextChangedListener(highlighter);
            }
        });
    }

    private void Scroll()
    {
        if (Main(()=>_editor.Text!.Count(c=>c=='\n')) != 999)
            Text(LongSample(1000));
        Main(()=>{
            int bottom=Math.Max(0,_editor.Layout!.Height+_editor.TotalPaddingTop+_editor.TotalPaddingBottom-_editor.Height);
            Assert(bottom>0,"native long-text scroll extent");
            for(int i=0;i<16;i++)
            {
                int target=i%2==0?bottom:0;
                _editor.ScrollTo(0,target);
                Equal(_editor.ScrollY,target,"native scroll position");
            }
            _editor.ScrollTo(0,bottom);
            _editor.Invalidate();
        });
        Shot("04-rapid-scroll");
        // Compare native metrics on a long-line representative sample, avoiding
        // the unrealistic cost of forcibly removing thousands of paint spans.
        Text(LongSample(40));
        int[] before=Main(()=>Enumerable.Range(0,_editor.Layout!.LineCount).Select(i=>_editor.Layout.GetLineBaseline(i)).ToArray());
        Main(()=>{foreach(var span in Spans(0,Editable.Length())) Editable.RemoveSpan(span);});
        Idle();
        int[] plain=Main(()=>Enumerable.Range(0,_editor.Layout!.LineCount).Select(i=>_editor.Layout.GetLineBaseline(i)).ToArray());
        Assert(before.SequenceEqual(plain),"paint-only spans preserve all native visual baselines");
    }

    private Button Button(string text, Activity? activity=null) =>
        Views((activity??_activity).Window!.DecorView).OfType<Button>().First(b=>b.Text==text);
    private void SaveReopen()
    {
        string s="label P1\n    number 日期 = 2026\n    txt 今天是{日期}年"+new string('X',1000)+"\n";
        Text(s);
        Main(()=>Assert(Button("保存").PerformClick(),"save click"));
        Until(()=>File.ReadAllText(_path)==s,"actual file save");
        Idle(); Shot("05-script-saved");
        Main(()=>Assert(Button("返回").PerformClick(),"close click"));
        Until(()=>_activity.IsFinishing||_activity.IsDestroyed,"editor closes");
        Open();
        Equal(Main(()=>_editor.Text),s,"reopened raw text");
        Main(()=>Role(s,"{日期}",MgsPalette.Variable));
        Shot("06-script-reopened");
    }

    private void ProjectRegression()
    {
        Main(()=>_activity.Finish());
        var intent=new Intent(this,typeof(MainActivity));intent.AddFlags(ActivityFlags.NewTask);
        var main=Launch<MainActivity>(intent);
        Idle();
        Main(()=>{var btn=Button("项目",main);Assert(btn.PerformClick(),"project tab");});
        Idle();
        var list=Main(()=>Views(main.Window!.DecorView).OfType<ListView>().Single());
        Main(()=>Assert(list.Adapter!.Count>0,"real project entries"));
        Shot("07-project-regression");
        // Data and disk behavior are covered separately; verify UI buttons still exist.
        Main(()=>{
            Assert(Button("+  新建文件夹",main).Enabled,"folder button enabled");
            Assert(Button("+  新建文件",main).Enabled,"file button enabled");
        });
    }
}
