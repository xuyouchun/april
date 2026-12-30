/*
 *  April.Ide.Core.dll
 *
 *  Document: a text that is edited: a file or a new one that has no file yet. It owns the buffer (the text and its undo steps), so an editor can come and go.
 */

using System;
using System.Forms.Text;
using System.IO;
using April.DevTools.Languages;
using April.DevTools.Workspace;

public class Document
{
    private string __path = "";
    private int __number;
    private bool __modified;
    private bool __loading;
    private string __eol = "\n";
    private SourceEncoding __encoding = SourceText.NewFile;        // the encoding of the file (a new document is saved as UTF-8 with a byte order mark)
    private DateTime __lastWrite;
    private LanguageSupport __language = Languages.PlainText;

    public TextBuffer Buffer = new TextBuffer();

    // The name, the path, the language or the modified flag changed.
    public event Action Changed;

    // Every edit of the text (Changed is told when the state changes: the first edit, the save, the language).  
    public event Action TextEdited;

    public Document()
    {
        Buffer.Changed += OnBufferChanged;
    }

    // A document without a file; the number makes its name ("Untitled 1").
    public static Document CreateUntitled(int number)
    {
        Document d = new Document();
        d.__number = number;
        return d;
    }

    // The document of a file; the file must exist.
    public static Document Open(string path)
    {
        Document d = new Document();
        d.Load(path);
        return d;
    }

    public string Path => __path;

    public bool IsUntitled => __path.Length == 0;

    public string Title => IsUntitled ? "Untitled " + __number : System.IO.Path.GetFileName(__path);

    public bool Modified => __modified;

    public LanguageSupport Language
    {
        get => __language;
        set { __language = value; RaiseChanged(); }
    }

    // "\n" or "\r\n": the line ends that the file had; they are written back.
    public string LineEnding
    {
        get => __eol;
        set { __eol = value; }
    }

    public string Text => Buffer.GetText();

    private void OnBufferChanged(int position, int removed, int inserted)
    {
        if (!__loading && TextEdited != null)
            TextEdited();

        if (!__loading && !__modified)
        {
            __modified = true;
            RaiseChanged();
        }
    }

    private void RaiseChanged()
    {
        if (Changed != null)
            Changed();
    }

    private void Load(string path)
    {
        string full = PathUtil.Normalize(System.IO.Path.GetFullPath(path));
        string raw = SourceText.Read(full, out SourceEncoding encoding);
        __encoding = encoding;

        __loading = true;
        Buffer.Delete(0, Buffer.Length);
        Buffer.Insert(0, raw);
        Buffer.ClearUndo();
        __loading = false;

        __eol = raw.IndexOf("\r\n") >= 0 ? "\r\n" : "\n";
        __path = full;
        __modified = false;
        __lastWrite = File.GetLastWriteTimeUtc(full);
        __language = Languages.ForPath(full);
        RaiseChanged();
    }

    // Reads the file again (the changes in the editor are lost).
    public void Reload()
    {
        if (!IsUntitled)
            Load(__path);
    }

    // The file was written by another program after this document read or wrote it.
    public bool ChangedOnDisk
    {
        get
        {
            if (IsUntitled || !File.Exists(__path))
                return false;

            return File.GetLastWriteTimeUtc(__path) != __lastWrite;
        }
    }

    public void Save()
    {
        if (IsUntitled)
            throw new InvalidOperationException("the document has no file");

        Write(__path);
    }

    public void SaveAs(string path)
    {
        string full = PathUtil.Normalize(System.IO.Path.GetFullPath(path));
        Write(full);
        __path = full;
        __language = Languages.ForPath(full);
        RaiseChanged();
    }

    private void Write(string full)
    {
        string text = Buffer.GetText();
        if (__eol == "\r\n")
            text = text.Replace("\n", "\r\n");

        SourceText.Write(full, text, __encoding);
        __lastWrite = File.GetLastWriteTimeUtc(full);
        __modified = false;
        RaiseChanged();
    }
}
