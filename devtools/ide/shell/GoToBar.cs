/*
 *  April.Ide.Shell.dll
 *
 *  GoToBar: a line at the bottom of the editor to go to a line: "12" or "12:5" and Enter; Esc closes it.
 */

import System;
import System.Forms;
import April.DevTools.Controls;

using System;
using System.Forms;
using System.Forms.Platform;
using April.DevTools.Controls;

internal class GoToField : TextBox
{
    public GoToBar Bar;

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.Escape)
        {
            Bar.Close();
            e.Handled = true;
        }
        else
            base.OnKeyDown(e);
    }
}

public class GoToBar : Panel
{
    private Label __label;
    private GoToField __field;

    public CodeEditor? Editor;

    public event Action Closed;

    public GoToBar()
    {
        Visible = false;
        Border = true;

        __label = new Label("Go to line:");
        __field = new GoToField();
        __field.Bar = this;
        __field.EnterPressed += OnEnter;

        Controls.Add(__label);
        Controls.Add(__field);
    }

    public string Query
    {
        get => __field.Text;
        set { __field.Text = value; }
    }

    public int PreferredHeight => Font.Height + 2 * Theme.Px(6) + 2 * Theme.Px(4);

    public void Open()
    {
        Visible = true;
        SetSize(Width, PreferredHeight);
        __field.Text = "";
        RequestLayout();
        __field.Focus();
    }

    public void Close()
    {
        Visible = false;
        if (Editor != null)
            Editor.Focus();

        if (Closed != null)
            Closed();
    }

    // "12" or "12:5": false when the text is not a place.
    public static bool TryParse(string text, out int line, out int column)
    {
        line = 0;
        column = 1;
        string[] parts = text.Trim().Split(':');
        if (parts.Length < 1 || parts.Length > 2 || !int.TryParse(parts[0].Trim(), out line) || line < 1)
            return false;

        if (parts.Length == 2 && (!int.TryParse(parts[1].Trim(), out column) || column < 1))
            return false;

        return true;
    }

    // Goes to the place of the field and closes the bar; false (and the bar stays) when the text is not a place.
    public bool Go()
    {
        int line, column;
        if (Editor == null || !TryParse(__field.Text, out line, out column))
            return false;

        Editor.GoTo(line, column);
        Close();
        return true;
    }

    private void OnEnter()
    {
        Go();
    }

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int pad = t.Px(4);
        int h = Height - 2 * pad;
        int lw = __label.GetPreferredSize().Width;
        __label.SetBounds(pad, pad, lw, h);
        __field.SetBounds(2 * pad + lw, pad, Math.Min(t.Px(160), Math.Max(t.Px(40), Width - 3 * pad - lw)), h);
    }
}
