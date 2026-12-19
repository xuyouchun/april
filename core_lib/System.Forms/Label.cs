/*
 *  System.Forms.dll
 *
 *  Label: text that the user does not edit (lines are separated by \n; no wrapping).
 */

import System;
import System.Drawing;

using System;
using System.Drawing;

public class Label : Control
{
    private TextAlign __align = TextAlign.Left;
    private bool __autoSize = true;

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

    public Label() { }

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
