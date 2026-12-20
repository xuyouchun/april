/*
 *  April.Ide.Editor.dll
 *
 *  DocumentView: what shows a document: the find bar above and the code editor (that edits the buffer of the document). The options of the IDE are applied here.
 */

import System;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Languages;
import April.DevTools.Settings;
import April.DevTools.Workspace;
import April.Ide.Core;

using System;
using System.Forms;
using April.DevTools.Controls;
using April.Ide.Core;

public class DocumentView : Panel
{
    private Document __document;
    private CodeEditor __editor;
    private FindBar __find;

    public DocumentView(Document document, IdeOptions options)
    {
        __document = document;

        __find = new FindBar();
        __find.Dock = System.Forms.Dock.Top;

        __editor = new CodeEditor(document.Buffer);
        __editor.Dock = System.Forms.Dock.Fill;
        __editor.Language = document.Language;
        __find.Editor = __editor;

        Controls.Add(__find);
        Controls.Add(__editor);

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
