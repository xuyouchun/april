/*
 *  April.Ide.Core.dll
 *
 *  DocumentManager: the documents that are open, and the one that is active. Opening a file that is open gives the document that is there.
 */

import System;
import April.DevTools.Workspace;

using System;
using System.Collections;
using April.DevTools.Workspace;

public class DocumentManager
{
    private List<Document> __documents = new List<Document>();
    private Document? __active;
    private int __untitled;

    public event Action<Document> Opened;
    public event Action<Document> Closed;
    public event Action ActiveChanged;

    public int Count => __documents.Count;

    public Document this[int index] => __documents[index];

    public int IndexOf(Document d) => __documents.IndexOf(d);

    public Document? Active
    {
        get => __active;
        set
        {
            if (value != null && __documents.IndexOf(value) < 0)
                throw new ArgumentException("the document is not open");

            if (value != __active)
            {
                __active = value;
                if (ActiveChanged != null)
                    ActiveChanged();
            }
        }
    }

    public Document? Find(string path)
    {
        string p = PathUtil.Normalize(System.IO.Path.GetFullPath(path));
        for (int i = 0; i < __documents.Count; i++)
            if (string.Equals(__documents[i].Path, p, StringComparison.OrdinalIgnoreCase))
                return __documents[i];

        return null;
    }

    // The document of the file, made active; it is read when it is not open yet.
    public Document Open(string path)
    {
        Document? d = Find(path);
        if (d == null)
        {
            d = Document.Open(path);
            Add(d);
        }

        Active = d;
        return d;
    }

    // A new document without a file, made active.
    public Document New()
    {
        __untitled++;
        Document d = Document.CreateUntitled(__untitled);
        Add(d);
        Active = d;
        return d;
    }

    private void Add(Document d)
    {
        __documents.Add(d);
        if (Opened != null)
            Opened(d);
    }

    // Closes the document (it does not ask to save: the shell does); the next one is active (the one before when it was the last).
    public void Close(Document d)
    {
        int i = __documents.IndexOf(d);
        if (i < 0)
            return;

        __documents.RemoveAt(i);
        if (Closed != null)
            Closed(d);

        if (__active == d)
        {
            __active = null;
            Active = __documents.Count == 0 ? null : __documents[Math.Min(i, __documents.Count - 1)];
            if (__documents.Count == 0 && ActiveChanged != null)
                ActiveChanged();
        }
    }

    public List<Document> ModifiedDocuments()
    {
        List<Document> r = new List<Document>();
        for (int i = 0; i < __documents.Count; i++)
            if (__documents[i].Modified)
                r.Add(__documents[i]);

        return r;
    }

    // Saves the documents that are modified and have a file; the number of them.
    public int SaveAll()
    {
        int n = 0;
        for (int i = 0; i < __documents.Count; i++)
        {
            Document d = __documents[i];
            if (d.Modified && !d.IsUntitled)
            {
                d.Save();
                n++;
            }
        }

        return n;
    }
}
