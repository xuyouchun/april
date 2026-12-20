/*
 *  April.DevTools.Controls.dll
 *
 *  FindBar: the bar above an editor to find (and replace) text: the field, previous and next, case and whole words, the count of the matches. Enter in the field
 *  goes to the next match, Shift+Enter to the previous one, Esc closes the bar.
 */

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// The field of the bar: the keys that the bar knows.
internal class FindField : TextBox
{
    public FindBar Bar;

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.Escape)
        {
            Bar.Close();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && e.Shift)
        {
            Bar.FindPrevious();
            e.Handled = true;
        }
        else
            base.OnKeyDown(e);
    }
}

public class FindBar : Panel
{
    private CodeEditor? __editor;
    private FindField __find;
    private FindField __replace;
    private Button __prev, __next, __replaceOne, __replaceAll, __close;
    private CheckBox __case, __word;
    private Label __status;
    private bool __showReplace;

    public event Action Closed;

    public FindBar()
    {
        Visible = false;
        Border = true;

        __find = new FindField();
        __find.Bar = this;
        __find.TextChanged += QueryChanged;
        __find.EnterPressed += OnEnter;

        __replace = new FindField();
        __replace.Bar = this;
        __replace.Visible = false;

        __prev = new Button("<");
        __prev.ToolTipText = "Previous (Shift+Enter)";
        __prev.Click += FindPreviousClicked;
        __next = new Button(">");
        __next.ToolTipText = "Next (Enter)";
        __next.Click += FindNextClicked;
        __close = new Button("x");
        __close.Click += CloseClicked;
        __replaceOne = new Button("Replace");
        __replaceOne.Click += ReplaceClicked;
        __replaceAll = new Button("All");
        __replaceAll.Click += ReplaceAllClicked;

        __case = new CheckBox("Aa");
        __case.ToolTipText = "Match case";
        __case.CheckedChanged += QueryChanged;
        __word = new CheckBox("Word");
        __word.ToolTipText = "Whole words";
        __word.CheckedChanged += QueryChanged;

        __status = new Label("");

        Controls.Add(__find);
        Controls.Add(__replace);
        Controls.Add(__prev);
        Controls.Add(__next);
        Controls.Add(__case);
        Controls.Add(__word);
        Controls.Add(__status);
        Controls.Add(__replaceOne);
        Controls.Add(__replaceAll);
        Controls.Add(__close);
        __replaceOne.Visible = false;
        __replaceAll.Visible = false;
    }

    public CodeEditor? Editor
    {
        get => __editor;
        set { __editor = value; }
    }

    public string Query
    {
        get => __find.Text;
        set { __find.Text = value; }
    }

    public string Replacement
    {
        get => __replace.Text;
        set { __replace.Text = value; }
    }

    public bool MatchCase
    {
        get => __case.Checked;
        set { __case.Checked = value; }
    }

    public bool WholeWord
    {
        get => __word.Checked;
        set { __word.Checked = value; }
    }

    public bool ShowReplace
    {
        get => __showReplace;
        set
        {
            __showReplace = value;
            __replace.Visible = value;
            __replaceOne.Visible = value;
            __replaceAll.Visible = value;
            SetSize(Width, PreferredHeight);
            RequestLayout();
        }
    }

    public string Status => __status.Text;

    private int RowHeight => Font.Height + 2 * Theme.Px(6);

    public int PreferredHeight => Theme.Px(4) + (__showReplace ? 2 : 1) * (RowHeight + Theme.Px(4));

    // Shows the bar, with the selected text of the editor as the query, and puts the cursor to the field.
    public void Open(bool replace)
    {
        Visible = true;
        ShowReplace = replace;

        if (__editor != null && __editor.HasSelection && __editor.SelectedText.IndexOf('\n') < 0)
            __find.Text = __editor.SelectedText;

        __find.Focus();
        __find.SelectAll();
        UpdateStatus();
    }

    public void Close()
    {
        Visible = false;
        if (__editor != null)
            __editor.Focus();

        if (Closed != null)
            Closed();
    }

    ////////// ////////// ////////// ////////// //////////
    // Finding

    // Selects the next match after the selection (from the start when there is none after it); false when there is no match.
    public bool FindNext()
    {
        if (__editor == null || Query.Length == 0)
            return false;

        string text = __editor.Text;
        int start = __editor.SelectionStart + __editor.SelectionLength;
        int i = TextSearch.Find(text, Query, start, MatchCase, WholeWord);
        if (i < 0)
            i = TextSearch.Find(text, Query, 0, MatchCase, WholeWord);

        return Show(i);
    }

    public bool FindPrevious()
    {
        if (__editor == null || Query.Length == 0)
            return false;

        string text = __editor.Text;
        int i = TextSearch.FindLast(text, Query, __editor.SelectionStart, MatchCase, WholeWord);
        if (i < 0)
            i = TextSearch.FindLast(text, Query, text.Length + 1, MatchCase, WholeWord);

        return Show(i);
    }

    private bool Show(int index)
    {
        if (__editor == null)
            return false;

        if (index >= 0)
            __editor.Select(index, Query.Length);

        UpdateStatus();
        return index >= 0;
    }

    // The selection is a match: it is replaced and the next one is selected; else the next match is selected.
    public bool Replace()
    {
        if (__editor == null || Query.Length == 0)
            return false;

        if (__editor.HasSelection && TextSearch.Find(__editor.SelectedText, Query, 0, MatchCase, WholeWord) == 0 && __editor.SelectionLength == Query.Length)
            __editor.InsertText(Replacement);

        return FindNext();
    }

    // All the matches are replaced (one step of undo); the number of them.
    public int ReplaceAllMatches()
    {
        if (__editor == null || Query.Length == 0)
            return 0;

        string text = __editor.Text;
        int count;
        string result = TextSearch.ReplaceAll(text, Query, Replacement, MatchCase, WholeWord, out count);
        if (count > 0)
        {
            int caret = Math.Min(__editor.CaretPosition, result.Length);
            __editor.Buffer.Replace(0, text.Length, result);
            __editor.CaretPosition = caret;
        }

        __status.Text = count == 1 ? "1 replaced" : count + " replaced";
        return count;
    }

    private void UpdateStatus()
    {
        if (__editor == null || Query.Length == 0)
        {
            __status.Text = "";
            return;
        }

        string text = __editor.Text;
        int total = TextSearch.Count(text, Query, MatchCase, WholeWord);
        if (total == 0)
        {
            __status.Text = "No results";
            return;
        }

        int index = -1;
        if (__editor.HasSelection && __editor.SelectionLength == Query.Length && TextSearch.Find(__editor.SelectedText, Query, 0, MatchCase, WholeWord) == 0)
            index = TextSearch.CountBefore(text, Query, __editor.SelectionStart, MatchCase, WholeWord) + 1;

        __status.Text = index > 0 ? index + " of " + total : total + " found";
    }

    // The query changed: the first match from the selection on is shown.
    private void QueryChanged()
    {
        if (__editor == null || Query.Length == 0)
        {
            UpdateStatus();
            return;
        }

        string text = __editor.Text;
        int i = TextSearch.Find(text, Query, __editor.SelectionStart, MatchCase, WholeWord);
        if (i < 0)
            i = TextSearch.Find(text, Query, 0, MatchCase, WholeWord);

        Show(i);
    }

    private void OnEnter() { FindNext(); }
    private void FindNextClicked() { FindNext(); }
    private void FindPreviousClicked() { FindPrevious(); }
    private void ReplaceClicked() { Replace(); }
    private void ReplaceAllClicked() { ReplaceAllMatches(); }
    private void CloseClicked() { Close(); }

    ////////// ////////// ////////// ////////// //////////
    // Layout

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int pad = t.Px(4);
        int rh = RowHeight;
        int w = Width;

        // Row 1, from the right: close, status, word, case, next, previous; the field has the rest.
        int x = w - pad;
        int bw = Math.Max(rh, t.Px(28));

        x -= bw;
        __close.SetBounds(x, pad, bw, rh);

        int sw = Math.Max(t.Px(70), __status.GetPreferredSize().Width);
        x -= sw + pad;
        __status.SetBounds(x, pad, sw, rh);

        int ww = __word.GetPreferredSize().Width;
        x -= ww + pad;
        __word.SetBounds(x, pad, ww, rh);

        int cw = __case.GetPreferredSize().Width;
        x -= cw + pad;
        __case.SetBounds(x, pad, cw, rh);

        x -= bw + pad;
        __next.SetBounds(x, pad, bw, rh);
        x -= bw + pad;
        __prev.SetBounds(x, pad, bw, rh);

        __find.SetBounds(pad, pad, Math.Max(t.Px(40), x - 2 * pad), rh);

        if (__showReplace)
        {
            int y = pad + rh + pad;
            int allW = Math.Max(bw, __replaceAll.GetPreferredSize().Width);
            int oneW = Math.Max(bw, __replaceOne.GetPreferredSize().Width);
            int rx = w - pad - allW;
            __replaceAll.SetBounds(rx, y, allW, rh);
            rx -= oneW + pad;
            __replaceOne.SetBounds(rx, y, oneW, rh);
            __replace.SetBounds(pad, y, Math.Max(t.Px(40), rx - 2 * pad), rh);
        }
    }
}
