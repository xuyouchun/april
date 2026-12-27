/*
 *  April.Ide.Editor.dll
 *
 *  DocumentView: what shows a document: the find bar above and the code editor (that edits the buffer of the document). The options of the IDE are applied here.
 */

using System;
using System.Forms;
using April.DevTools.Controls;
using April.Ide.Core;

public class DocumentView : Panel
{
    private Document __document;
    private CodeEditor __editor;
    private FindBar __find;
    private Control? __companion;

    public DocumentView(Document document, IdeOptions options)
    {
        __document = document;

        __find = new FindBar();
        __find.Dock = System.Forms.Dock.Top;

        __editor = new CodeEditor(document.Buffer);
        __editor.Dock = System.Forms.Dock.Fill;
        __editor.Language = document.Language;
        __find.Editor = __editor;

        // A companion (the designer of a form) is beside the code.
        Control? companion = DocumentCompanions.Create(document, __editor);
        if (companion == null)
        {
            Controls.Add(__find);
            Controls.Add(__editor);
        }
        else
        {
            SplitContainer split = new SplitContainer();
            split.Dock = System.Forms.Dock.Fill;
            split.Panel1.Controls.Add(__find);
            split.Panel1.Controls.Add(__editor);
            companion.Dock = System.Forms.Dock.Fill;
            split.Panel2.Controls.Add(companion);
            split.Panel1MinSize = 200;
            split.Panel2MinSize = 200;
            Controls.Add(split);
            __companion = companion;
        }

        document.Changed += OnDocumentChanged;
        ApplyOptions(options);
    }

    public Document Document => __document;

    public CodeEditor Editor => __editor;

    public FindBar FindBar => __find;

    private void OnDocumentChanged()
    {
        if (__editor.Language != __document.Language)
            __editor.Language = __document.Language;
    }

    public void ApplyOptions(IdeOptions options)
    {
        __editor.Scheme = options.Scheme;
        __editor.TabSize = options.TabSize;
        __editor.IndentSize = options.TabSize;
        __editor.UseSpaces = options.UseSpaces;
        __editor.ShowLineNumbers = options.ShowLineNumbers;
        __editor.HighlightCurrentLine = options.HighlightCurrentLine;
        __editor.AutoComplete = options.AutoComplete;
    }

    public void FocusEditor()
    {
        __editor.Focus();
    }

    // The find bar is open (with the replace row when `replace`).
    public void OpenFind(bool replace)
    {
        __find.Open(replace);
    }
}
