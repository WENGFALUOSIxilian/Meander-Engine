using System.Diagnostics;
using System.Text;
using ME.Core;

var temp = Path.Combine(Path.GetTempPath(), "ME-Test-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temp);
int passed = 0, failed = 0;
async Task Test(string name, Func<Task> run)
{
    try { await run(); Console.WriteLine("PASS " + name); passed++; }
    catch (Exception ex) { Console.WriteLine("FAIL " + name + ": " + ex); failed++; }
}
static void Assert(bool ok, string reason = "assertion failed") { if (!ok) throw new Exception(reason); }
static void Reject(Action action)
{
    try { action(); } catch (Exception ex) when (ex is IOException or ArgumentException) { return; }
    throw new Exception("expected rejection");
}
Task Sync(Action a) { a(); return Task.CompletedTask; }

try
{
    var store = new ProjectStore(temp);
    string scripts = Path.Combine(store.Root, "Scripts");
    await Test("project bootstrap / idempotence", () => Sync(() =>
    {
        foreach (var n in new[] {"Assets","Scripts","Images","Resources"})
            Assert(Directory.Exists(Path.Combine(store.Root,n)));
        var existing = Path.Combine(scripts,"keep.txt"); File.WriteAllText(existing,"keep");
        _ = new ProjectStore(temp);
        Assert(File.ReadAllText(existing) == "keep");
    }));
    await Test("nested directories / root boundary", () => Sync(() =>
    {
        var child = store.Create(scripts,"中文文件夹",true);
        var grand = store.Create(child,"deep",true);
        Assert(store.Parent(grand) == child);
        Assert(store.Parent(store.Root) == store.Root);
        Assert(store.DisplayPath(grand) == "MyProject/Scripts/中文文件夹/deep");
        Reject(() => store.Validate(Path.Combine(store.Root,"..","other")));
        Reject(() => store.Create(scripts,"../escape",false));
        Reject(() => store.Create(scripts,"a/b",false));
        Reject(() => store.Create(scripts,"..",true));
    }));
    await Test("default MGS / old MGC / TXT / long and Chinese names", () => Sync(() =>
    {
        var a = store.Create(scripts,"剧情",false);
        Assert(a.EndsWith(".mgs"));
        Assert(ProjectStore.SupportsScript(a));
        Assert(ProjectStore.SupportsScript("OLD.MGC"));
        Assert(ProjectStore.SupportsScript("notes.txt"));
        Assert(!ProjectStore.SupportsScript("image.png"));
        string longName = new('x',180);
        var b = store.Create(scripts,longName,false);
        Assert(File.Exists(b));
        Assert(store.List(scripts).Any(e => e.Name == "剧情.mgs"));
    }));
    await Test("duplicate prevention", () => Sync(() =>
    {
        string a = Path.Combine(scripts,"剧情.mgs");
        File.WriteAllText(a,"original");
        Reject(() => store.Create(scripts,"剧情",false));
        Assert(File.ReadAllText(a) == "original");
        Reject(() => store.Create(scripts,"剧情.mgs",true));
    }));
    await Test("link traversal rejection (Linux)", () => Sync(() =>
    {
        var external = Path.Combine(temp,"outside"); Directory.CreateDirectory(external);
        var link = Path.Combine(scripts,"link");
        Directory.CreateSymbolicLink(link,external);
        Reject(() => store.Validate(Path.Combine(link,"script.mgs")));
        Reject(() => store.Create(link,"x",false));
        Assert(!File.Exists(Path.Combine(external,"x.mgs")));
        Directory.Delete(link);
    }));
    await Test("edit/save/reopen UTF8 Chinese and emoji/dirty state", async () =>
    {
        var path = store.Create(scripts,"save-test",false);
        var doc = await ScriptDocument.LoadAsync(path);
        Assert(!doc.IsDirty(""));
        var value = "label Main\ntxt 你好😀\njump end\n";
        Assert(doc.IsDirty(value));
        await doc.SaveAsync(value);
        Assert(!doc.IsDirty(value));
        Assert((await ScriptDocument.LoadAsync(path)).SavedText == value);
        Assert(doc.IsDirty(value + "x"));
        Assert(!doc.IsDirty(value)); // undo to saved value
    });
    await Test("UTF8 BOM preservation and CRLF", async () =>
    {
        var path = store.Create(scripts,"bom.txt",false);
        await File.WriteAllTextAsync(path,"你好\r\n",new UTF8Encoding(true));
        var doc = await ScriptDocument.LoadAsync(path);
        Assert(doc.SavedText == "你好\r\n");
        await doc.SaveAsync("新\r\n");
        var bytes = File.ReadAllBytes(path);
        Assert(bytes.Take(3).SequenceEqual(new byte[]{0xef,0xbb,0xbf}));
        Assert((await ScriptDocument.LoadAsync(path)).SavedText == "新\r\n");
    });
    await Test("failed save stays dirty, no stale temp", async () =>
    {
        var path = store.Create(scripts,"deleted",false);
        var doc = await ScriptDocument.LoadAsync(path);
        File.Delete(path);
        bool failedSave = false;
        try { await doc.SaveAsync("unsaved"); } catch (IOException) { failedSave = true; }
        Assert(failedSave); Assert(doc.IsDirty("unsaved")); Assert(!File.Exists(path));
        Assert(!Directory.EnumerateFiles(scripts,".me-save-*.tmp").Any());
    });
    await Test("invalid UTF8 rejected, original preserved", async () =>
    {
        var path = store.Create(scripts,"bad",false);
        byte[] original = [0xff,0xfe,0xf0];
        File.WriteAllBytes(path,original);
        try { await ScriptDocument.LoadAsync(path); throw new Exception("expected invalid UTF8"); }
        catch (DecoderFallbackException) {}
        Assert(File.ReadAllBytes(path).SequenceEqual(original));
    });
    await Test("line index blank lines, soft-wrap offsets and UTF16", () => Sync(() =>
    {
        var index = new LineIndex();
        index.Update(""); Assert(index.LineCount == 1 && index.NumberAtStart(0) == 1);
        index.Update("a😀\n\n中文 long line\n");
        Assert(index.LineCount == 4);
        Assert(index.NumberAtStart(0)==1 && index.NumberAtStart(4)==2 && index.NumberAtStart(5)==3);
        Assert(index.NumberAtStart(6)==0); // wrapped continuation won't repeat logical number
        Assert(index.NumberAtStart("a😀\n\n中文 long line\n".Length)==4);
        index.Update("a\nb"); Assert(index.LineCount==2 && index.NumberAtStart(2)==2);
    }));
    await Test("line index 100k lines stress (host, not Android typing)", () => Sync(() =>
    {
        var text = string.Concat(Enumerable.Repeat("txt 你好 world\n",100_000));
        var index = new LineIndex();
        var sw = Stopwatch.StartNew();
        index.Update(text);
        for (int i=0;i<100000;i++) Assert(index.NumberAtStart(i*("txt 你好 world\n".Length))==i+1);
        Console.WriteLine($"Host line indexing + 100k exact lookups: {sw.Elapsed.TotalMilliseconds:F1} ms");
        Assert(index.LineCount == 100001);
    }));
}
finally { Directory.Delete(temp,true); }
Console.WriteLine($"SUMMARY: {passed} passed; {failed} failed");
return failed == 0 ? 0 : 1;
