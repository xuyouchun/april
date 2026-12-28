/*
 *  System.Forms.dll
 *
 *  Label: text that the user does not edit (lines are separated by \n; no wrapping).
 */

using System;
using System.Drawing;
using System.Forms.Platform;

public class Label : Control
{
    public override IconKind DefaultIcon => IconKind.CtlLabel;

    private TextAlign __align = TextAlign.Left;
    private bool __autoSize = true;

    [Property("How the text is placed in the control.", Category = "Appearance")]
    public TextAlign TextAlign
    {
        get => __align;
        set { __align = value; Invalidate(); }
    }

    // true: the preferred size is the one of the text.
    public bool AutoSize
    {
        get => __autoSize;
        set { __autoSize = value; RequestLayout(); }
    }

    private bool __copyable;

    // The text can be copied: the right button opens a menu with Copy (the text of the label); Ctrl+C does it when the label has the focus.
    public bool Copyable
    {
        get => __copyable;
        set
        {
            __copyable = value;
            if (value && ContextMenu == null)
            {
                ContextMenu menu = new ContextMenu();
                MenuItem copy = menu.Add("Copy", () => { if (Text.Length > 0) Host.SetClipboardText(Text); });
                menu.Opening += () => { copy.Enabled = Text.Length > 0; };
                ContextMenu = menu;
            }
        }
    }

    public override string? GetCopyText() => __copyable && Text.Length > 0 ? Text : null;

    public Label() { }

    public override bool NeedsDesignFrame => Text.Length == 0;

    public Label(string text)
    {
        Text = text;
    }

    public override Size GetPreferredSize()
    {
        if (!__autoSize)
            return Size;

        Font f = Font;
        string[] lines = Text.Split('\n');
        int w = 0;
        for (int i = 0; i < lines.Length; i++)
            w = Math.Max(w, f.MeasureWidth(lines[i]));

        Thickness p = Padding;
        return new Size(w + p.Horizontal, lines.Length * f.Height + p.Vertical);
    }

    public override void OnPaint(Graphics g)
    {
        base.OnPaint(g);

        Font f = Font;
        Color color = Enabled ? ForeColor : Theme.TextDisabled;
        Rectangle area = ContentRectangle;
        string[] lines = Text.Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            int w = f.MeasureWidth(lines[i]);
            int x = __align == TextAlign.Left ? area.X : (__align == TextAlign.Center ? area.X + (area.Width - w) / 2 : area.X + area.Width - w);
            g.DrawString(lines[i], f, color, x, area.Y + Math.Max(0, (area.Height - lines.Length * f.Height) / 2) + i * f.Height);
        }
    }
}
