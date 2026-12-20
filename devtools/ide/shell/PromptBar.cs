/*
 *  April.Ide.Shell.dll
 *
 *  PromptBar: a line at the bottom of the window that asks for a text (the name of a new file, the new name of a file): the label, a field, Enter accepts, Esc closes.
 */

import System;
import System.Forms;

using System;
using System.Forms;
using System.Forms.Platform;

internal class PromptField : TextBox
{
    public PromptBar Bar;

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

public class PromptBar : Panel
{
    private Label __label;
    private PromptField __field;
    private Action<string> __accept;

    // The control that has the focus again when the bar closes.
    public Control? Return;

    public PromptBar()
    {
        Visible = false;
        Border = true;

        __label = new Label("");
        __field = new PromptField();
        __field.Bar = this;
        __field.EnterPressed += OnEnter;

        Controls.Add(__label);
        Controls.Add(__field);
    }

    public bool IsOpen => Visible;

    public string Value
    {
        get => __field.Text;
        set { __field.Text = value; }
    }

    public string Label => __label.Text;

    public int PreferredHeight => Font.Height + 2 * Theme.Px(6) + 2 * Theme.Px(4);

    // Shows the bar with the label and the text; accept is called with the text when Enter is pressed (the bar is closed first).
    public void Ask(string label, string text, Action<string> accept)
    {
        __label.Text = label;
        __accept = accept;
        Visible = true;
        SetSize(Width, PreferredHeight);
        __field.Text = text;
        RequestLayout();
        __field.Focus();
        __field.SelectAll();
    }

    public void Close()
    {
        if (!Visible)
            return;

        Visible = false;
        __accept = null;
        if (Return != null)
            Return.Focus();
    }

    // Accepts the text of the field (what Enter does).
    public void Accept()
    {
        Action<string> accept = __accept;
        string text = __field.Text;
        Close();

        if (accept != null)
            accept(text);
    }

    private void OnEnter()
    {
        Accept();
    }

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int pad = t.Px(4);
        int h = Height - 2 * pad;
        int lw = __label.GetPreferredSize().Width;
        __label.SetBounds(pad, pad, lw, h);
        __field.SetBounds(2 * pad + lw, pad, Math.Min(t.Px(300), Math.Max(t.Px(40), Width - 3 * pad - lw)), h);
    }
}
