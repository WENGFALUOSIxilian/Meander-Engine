using System.Text;

namespace ME.Core;

public sealed class ScriptDocument
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private readonly bool _bom;
    public string Path { get; }
    public string SavedText { get; private set; }

    private ScriptDocument(string path, string savedText, bool bom)
    {
        Path = path;
        SavedText = savedText;
        _bom = bom;
    }

    public static async Task<ScriptDocument> LoadAsync(string path)
    {
        var bytes = await File.ReadAllBytesAsync(path).ConfigureAwait(false);
        bool bom = bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf;
        var offset = bom ? 3 : 0;
        return new ScriptDocument(path, Utf8.GetString(bytes, offset, bytes.Length - offset), bom);
    }

    public bool IsDirty(string text) => !string.Equals(text, SavedText, StringComparison.Ordinal);

    public async Task SaveAsync(string text)
    {
        if (!IsDirty(text)) return;
        string tmp = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path)!, ".me-save-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            byte[] bytes = Utf8.GetBytes(text);
            await using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous))
            {
                if (_bom) await stream.WriteAsync(new byte[] { 0xef, 0xbb, 0xbf }).ConfigureAwait(false);
                await stream.WriteAsync(bytes).ConfigureAwait(false);
                await stream.FlushAsync().ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
            }
            // Same-directory rename: don't truncate the saved file on an interrupted write.
            if (!File.Exists(Path)) throw new FileNotFoundException("原文件已不存在，未覆盖。", Path);
            File.Move(tmp, Path, true);
            SavedText = text;
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }
}
