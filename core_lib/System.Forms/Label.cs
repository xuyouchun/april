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
    private Boolean __autoSize = true;

    public TextAlign TextAlign
    {
        get => __align;
        set { __align = value; Invalidate(); }
    }

    // true: the preferred size is the one of the text.
    public Boolean AutoSize
    {
        get => __autoSize;
        set { __autoSize = value; RequestLayout(); }
    }

    public Label() { }

    public Label(String text)
    {
        Text = text;
    }

    public override Size GetPreferredSize()
    {
        if (!__autoSize)
            return Size;

        Font f = Font;
        String[] lines = Text.Split('\n');
        Int32 w = 0;
        for (Int32 i = 0; i < lines.Length; i++)
            w = Math.Max(w, f.MeasureWidth(lines[i]));

        Thickness p = Padding;
        return new Size(w + p.Horizontal, lines.Length * f.Height + p.Vertical);
    }

    public override Void OnPaint(Graphics g)
    {
        base.OnPaint(g);

        Font f = Font;
        Color color = Enabled ? ForeColor : Theme.TextDisabled;
        Rectangle area = ContentRectangle;
        String[] lines = Text.Split('\n');

        for (Int32 i = 0; i < lines.Length; i++)
        {
            Int32 w = f.MeasureWidth(lines[i]);
            Int32 x = __align == TextAlign.Left ? area.X : (__align == TextAlign.Center ? area.X + (area.Width - w) / 2 : area.X + area.Width - w);
            g.DrawString(lines[i], f, color, x, area.Y + Math.Max(0, (area.Height - lines.Length * f.Height) / 2) + i * f.Height);
        }
    }
}
