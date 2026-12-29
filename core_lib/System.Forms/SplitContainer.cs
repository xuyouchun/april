/*
 *  System.Forms.dll
 *
 *  SplitContainer: two panels with a bar between them that the mouse moves. Orientation.Vertical: the panels are side by side (the bar is vertical).
 *  StatusBar: a bar of sections of text at the bottom of a window.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class SplitContainer : Control
{
    public override IconKind DefaultIcon => IconKind.CtlSplitContainer;

    private Panel __panel1, __panel2;
    private Orientation __orientation = Orientation.Vertical;
    private int __distance = -1;              // device pixels of the first panel; -1: the half
    private int __min1 = -1, __min2 = -1;
    private bool __dragging, __hover;

    public SplitContainer()
    {
        __panel1 = new Panel();
        __panel2 = new Panel();
        Controls.Add(__panel1);
        Controls.Add(__panel2);
    }

    public Panel Panel1 => __panel1;
    public Panel Panel2 => __panel2;

    [Property("Whether the children (or the two parts) are in a row or in a column.", Category = "Layout")]
    public Orientation Orientation
    {
        get => __orientation;
        set { __orientation = value; RequestLayout(); }
    }

    public int SplitterWidth => Math.Max(3, Theme.Px(5));

    // The size of the first panel along the Orientation (device pixels).
    [Property("The distance of the bar from the start of the container, in pixels.", Category = "Behavior")]
    public int SplitterDistance
    {
        get => Clamp(__distance >= 0 ? __distance : (Total - SplitterWidth) / 2);
        set { __distance = Math.Max(0, value); RequestLayout(); Invalidate(); }
    }

    public int Panel1MinSize
    {
        get => __min1 >= 0 ? __min1 : Theme.Px(40);
        set { __min1 = value; RequestLayout(); }
    }

    public int Panel2MinSize
    {
        get => __min2 >= 0 ? __min2 : Theme.Px(40);
        set { __min2 = value; RequestLayout(); }
    }

    private int Total => __orientation == Orientation.Vertical ? Width : Height;

    private int Clamp(int d)
    {
        int max = Total - SplitterWidth - Panel2MinSize;
        return Math.Max(0, Math.Min(d, Math.Max(Panel1MinSize, max)));
    }

    private Rectangle BarRect
    {
        get
        {
            int d = SplitterDistance, w = SplitterWidth;
            return __orientation == Orientation.Vertical ? new Rectangle(d, 0, w, Height) : new Rectangle(0, d, Width, w);
        }
    }

    public override void LayoutChildren()
    {
        int d = SplitterDistance, w = SplitterWidth;

        if (__orientation == Orientation.Vertical)
        {
            __panel1.SetBounds(0, 0, d, Height);
            __panel2.SetBounds(d + w, 0, Math.Max(0, Width - d - w), Height);
        }
        else
        {
            __panel1.SetBounds(0, 0, Width, d);
            __panel2.SetBounds(0, d + w, Width, Math.Max(0, Height - d - w));
        }
    }

    private bool OnBar(MouseEvent e) => BarRect.Contains(e.X, e.Y);

    // The bar can be dragged while the form is designed.
    public override bool WantsDesignMouse(int x, int y) => BarRect.Contains(x, y);

    // The bar was moved by the mouse (the new distance).
    public event Action SplitterMoved;

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left && OnBar(e))
            __dragging = true;
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__dragging)
        {
            int pos = __orientation == Orientation.Vertical ? e.X : e.Y;
            __distance = Clamp(pos - SplitterWidth / 2);
            RequestLayout();
            Invalidate();
            return;
        }

        bool over = OnBar(e);
        if (over != __hover)
        {
            __hover = over;
            Cursor = over ? (__orientation == Orientation.Vertical ? CursorKind.SizeWE : CursorKind.SizeNS) : CursorKind.Arrow;
            Invalidate();
        }
    }

    public override void OnMouseUp(MouseEvent e)
    {
        bool was = __dragging;
        __dragging = false;
        if (was && SplitterMoved != null)
            SplitterMoved();
    }

    public override void OnMouseLeave()
    {
        if (__hover)
        {
            __hover = false;
            Cursor = CursorKind.Arrow;
            Invalidate();
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        Rectangle r = BarRect;
        g.FillRectangle(__dragging || __hover ? t.Accent : t.Border, r.X, r.Y, r.Width, r.Height);
    }
}

public class StatusBar : Control
{
    public override IconKind DefaultIcon => IconKind.CtlStatusBar;

    private List<string> __texts;
    private List<int> __widths;       // device independent pixels; 0: takes what is left

    public StatusBar()
    {
        __texts = new List<string>();
        __widths = new List<int>();
        Dock = System.Forms.Dock.Bottom;
        AddSection("", 0);
    }

    public void AddSection(string text, int width)
    {
        __texts.Add(text);
        __widths.Add(width);
        Invalidate();
    }

    public int SectionCount => __texts.Count;

    // The parts are made again (a form file lists them).
    public void ClearSections()
    {
        __texts.Clear();
        __widths.Clear();
        Invalidate();
    }

    public int GetSectionWidth(int index) => __widths[index];

    // The place of a part, in the coordinates of the bar.
    public Rectangle SectionBounds(int index)
    {
        Theme t = Theme;
        int fixedWidth = 0;
        for (int i = 0; i < __widths.Count; i++)
            fixedWidth += t.Px(__widths[i]);

        int x = 0;
        for (int i = 0; i < __texts.Count; i++)
        {
            int w = __widths[i] == 0 ? Math.Max(0, Width - fixedWidth) : t.Px(__widths[i]);
            if (i == index)
                return new Rectangle(x, 0, w, Height);

            x += w;
        }

        return new Rectangle(0, 0, 0, 0);
    }

    public void SetSection(int index, string text)
    {
        if (__texts[index] != text)
        {
            __texts[index] = text;
            Invalidate();
        }
    }

    public string GetSection(int index) => __texts[index];

    // The text of the first section (the one that fills).
    [Property("The text associated with the control.", Category = "Appearance")]
    public override string Text
    {
        get => __texts[0];
        set { SetSection(0, value); }
    }

    public override Size GetPreferredSize() => new Size(Width, Font.Height + 2 * Theme.Px(4));

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(HasBackColor ? BackColor : t.Panel, 0, 0, Width, Height);
        g.DrawLine(new Pen(t.Border, t.BorderWidth), 0, 0, Width, 0);

        Font f = Font;
        int fixedWidth = 0;
        for (int i = 0; i < __widths.Count; i++)
            fixedWidth += t.Px(__widths[i]);

        int x = 0;
        int y = (Height - f.Height) / 2;
        for (int i = 0; i < __texts.Count; i++)
        {
            int w = __widths[i] == 0 ? Math.Max(0, Width - fixedWidth) : t.Px(__widths[i]);

            g.Save();
            g.IntersectClip(new Rectangle(x, 0, w, Height));
            g.DrawString(__texts[i], f, t.Text, x + t.Px(8), y);
            g.Restore();

            x += w;
            if (i < __texts.Count - 1)
                g.DrawLine(new Pen(t.Border, t.BorderWidth), x - 1, t.Px(4), x - 1, Height - t.Px(4));
        }
    }
}
