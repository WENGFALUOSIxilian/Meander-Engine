// QA-only controlled soft keyboard, not distributed in production.
// Tap actual on-screen buttons; calls cross the platform InputConnection IPC.
// In addition to installed real keyboard(s), this allows repeatable edge cases.
using Android.App;
using Android.Content;
using Android.InputMethodServices;
using Android.Views;
using Android.Widget;
using Android.Views.InputMethods;

namespace ME01A1.Qa;

[Service(Name="me.editor.QaImeService", Label="ME QA IME", Exported=true,
    Permission="android.permission.BIND_INPUT_METHOD")]
[IntentFilter(new[]{"android.view.InputMethod"})]
[MetaData("android.view.im", Resource="@xml/qa_ime")]
public sealed class MgsImeTestService : InputMethodService
{
    public override View OnCreateInputView()
    {
        var page=new LinearLayout(this){Orientation=Orientation.Vertical};
        var label=new TextView(this){Text="ME QA soft IME · Android InputConnection"};
        page.AddView(label);
        void Row(params (string Label,Action<IInputConnection> Action)[] keys)
        {
            var row=new LinearLayout(this){Orientation=Orientation.Horizontal};
            foreach(var k in keys)
            {
                var b=new Button(this){Text=k.Label}; b.SetAllCaps(false);
                b.Click+=(_,_)=>{var c=CurrentInputConnection;if(c is not null)k.Action(c);};
                row.AddView(b,new LinearLayout.LayoutParams(0,-2,1));
            }
            page.AddView(row);
        }
        Row(("空格",c=>c.CommitText(new Java.Lang.String(" "),1)),
            ("txt Hello World",c=>c.CommitText(new Java.Lang.String("txt Hello World"),1)));
        Row(("组合 中文",c=>c.SetComposingText(new Java.Lang.String("中文"),1)),
            ("提交 中文",c=>c.CommitText(new Java.Lang.String("中文"),1)),
            ("完成组合",c=>c.FinishComposingText()));
        Row(("回车 Commit",c=>c.CommitText(new Java.Lang.String("\n"),1)),
            ("回车 KeyEvent",c=>{c.SendKeyEvent(new Android.Views.KeyEvent(Android.Views.KeyEventActions.Down,Android.Views.Keycode.Enter));c.SendKeyEvent(new Android.Views.KeyEvent(Android.Views.KeyEventActions.Up,Android.Views.Keycode.Enter));}));
        Row(("组合换行",c=>c.SetComposingText(new Java.Lang.String("\n"),1)),
            ("批量 中+LF",c=>{c.BeginBatchEdit();try{c.CommitText(new Java.Lang.String("中"),1);c.CommitText(new Java.Lang.String("\n"),1);}finally{c.EndBatchEdit();}}));
        Row(("组合 World",c=>c.SetComposingText(new Java.Lang.String("World"),1)),
            ("提交 World+LF",c=>c.CommitText(new Java.Lang.String("World\n"),1)));
        return page;
    }
}
