/*
 *  System.Forms.dll
 *
 *  ScrollBar: a bar with a thumb. The content is Range long, the window on it is Page long, Value (0 .. Range - Page) is where the window starts.
 *  ScrollView: a control that shows a part of a bigger content (its Content panel) and has the bars that move it.
 */

using System;
using System.Drawing;
using System.Forms.Platform;

public class ScrollBar : Control
{
    private Orientation __orientation;
    private int __range = 100, __page = 10, __value, __small = 1;
    private bool __dragging, __hoverThumb;
    private int __dragOffset;

    public event Action ValueChanged;

    public ScrollBar(Orientation orientation)
    {
        __orientation = orientation;
    }

    public Orientation Orientation => __orientation;

    public int Range => __range;
    public int Page => __page;

    // How much an arrow key or a notch of the wheel moves.
    public int SmallChange
    {
        get => __small;
        set { __small = Math.Max(1, value); }
    }

    public int MaxValue => Math.Max(0, __range - __page);

    public void SetRange(int range, int page)
    {
        __range = Math.Max(0, range);
        __page = Math.Max(1, page);
        int v = Math.Min(__value, MaxValue);
        if (v != __value)
        {
            __value = v;
            RaiseChanged();
        }

        Invalidate();
    }

    [Property("The current value.", Category = "Behavior")]
    public int Value
    {
        get => __value;
        set
        {
            int v = Math.Max(0, Math.Min(value, MaxValue));
            if (v != __value)
            {
                __value = v;
                Invalidate();
                RaiseChanged();
            }
        }
    }

    private void RaiseChanged()
    {
        if (ValueChanged != null)
            ValueChanged();
    }

    public override Size GetPreferredSize()
    {
        int w = Theme.ScrollBarWidth;
        return __orientation == Orientation.Vertical ? new Size(w, Height) : new Size(Width, w);
    }

    private int TrackLength => __orientation == Orientation.Vertical ? Height : Width;

    private int ThumbLength
    {
        get
        {
            int track = TrackLength;
            if (__range <= __page)
                return track;

            return Math.Min(track, Math.Max(Theme.Px(20), (int)((long)track * __page / __range)));
        }
    }

    private int ThumbStart
    {
        get
        {
            int free = TrackLength - ThumbLength;
            return MaxValue == 0 ? 0 : (int)((long)free * __value / MaxValue);
        }
    }

    private Rectangle ThumbRect
    {
        get => __orientation == Orientation.Vertical ? new Rectangle(0, ThumbStart, Width, ThumbLength) : new Rectangle(ThumbStart, 0, ThumbLength, Height);
    }

    private int Along(MouseEvent e) => __orientation == Orientation.Vertical ? e.Y : e.X;

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left || MaxValue == 0)
            return;

        int pos = Along(e);
        int start = ThumbStart, length = ThumbLength;

        if (pos >= start && pos < start + length)
        {
            __dragging = true;
            __dragOffset = pos - start;
            Invalidate();
        }
        else
        {
            Value = __value + (pos < start ? -__page : __page);
        }
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__dragging)
        {
            int free = TrackLength - ThumbLength;
            if (free > 0)
                Value = (int)((long)(Along(e) - __dragOffset) * MaxValue / free);

            return;
        }

        bool over = ThumbRect.Contains(e.X, e.Y);
        if (over != __hoverThumb)
        {
            __hoverThumb = over;
            Invalidate();
        }
    }

    public override void OnMouseUp(MouseEvent e)
    {
        if (__dragging)
        {
            __dragging = false;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        if (__hoverThumb)
        {
            __hoverThumb = false;
            Invalidate();
        }
    }

    public override void OnMouseWheel(MouseEvent e)
    {
        if (MaxValue > 0 && __orientation == Orientation.Vertical)
        {
            Value = __value - e.DeltaY / 120 * __small * 3;
            e.Handled = true;
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(t.ScrollTrack, 0, 0, Width, Height);

        if (MaxValue == 0)
            return;

        Rectangle r = ThumbRect;
        int inset = Math.Max(1, t.Px(2));
        Color c = __dragging || __hoverThumb ? t.ScrollThumbHover : t.ScrollThumb;

        if (__orientation == Orientation.Vertical)
            g.FillRoundedRectangle(c, r.X + inset, r.Y, r.Width - 2 * inset, r.Height, t.Radius);
        else
            g.FillRoundedRectangle(c, r.X, r.Y + inset, r.Width, r.Height - 2 * inset, t.Radius);
    }
}

public class ScrollView : Control
{
    public override IconKind DefaultIcon => IconKind.CtlScrollView;

    private Panel __content;
    private ScrollBar __vertical, __horizontal;
    private Size __contentSize = new Size(0, 0);

    public ScrollView()
    {
        __content = new Panel();
        __vertical = new ScrollBar(Orientation.Vertical);
        __horizontal = new ScrollBar(Orientation.Horizontal);
        __vertical.ValueChanged += Scrolled;
        __horizontal.ValueChanged += Scrolled;

        Controls.Add(__content);
        Controls.Add(__vertical);
        Controls.Add(__horizontal);
    }

    // The controls of the content are added to Content.Controls; their places are in the coordinates of the content.
    public Panel Content => __content;

    // The size of the content; a 0 is the size of the view on that side.
    public Size ContentSize
    {
        get => __contentSize;
        set { __contentSize = value; RequestLayout(); }
    }

    public int ScrollX => __horizontal.Value;
    public int ScrollY => __vertical.Value;

    public void ScrollTo(int x, int y)
    {
        __horizontal.Value = x;
        __vertical.Value = y;
    }

    private void Scrolled()
    {
        __content.SetLocation(-__horizontal.Value, -__vertical.Value);
    }

    public override void LayoutChildren()
    {
        int bar = Theme.ScrollBarWidth;
        int viewW = Width, viewH = Height;
        int cw = __contentSize.Width, ch = __contentSize.Height;

        bool needV = ch > viewH;
        bool needH = cw > viewW - (needV ? bar : 0);
        if (needH)
            needV = ch > viewH - bar;
        if (needV)
            viewW -= bar;
        if (needH)
            viewH -= bar;

        __vertical.Visible = needV;
        __horizontal.Visible = needH;

        int contentW = cw > 0 ? Math.Max(cw, viewW) : viewW;
        int contentH = ch > 0 ? Math.Max(ch, viewH) : viewH;

        __vertical.SetBounds(Width - bar, 0, bar, viewH);
        __horizontal.SetBounds(0, Height - bar, viewW, bar);
        __vertical.SetRange(contentH, viewH);
        __horizontal.SetRange(contentW, viewW);
        __vertical.SmallChange = Font.Height;
        __horizontal.SmallChange = Font.Height;

        __content.SetBounds(-__horizontal.Value, -__vertical.Value, contentW, contentH);
    }

    public override void OnMouseWheel(MouseEvent e)
    {
        if (__vertical.Visible)
        {
            __vertical.Value = __vertical.Value - e.DeltaY / 120 * Font.Height * 3;
            e.Handled = true;
        }
    }

    public override void OnPaint(Graphics g)
    {
        g.FillRectangle(HasBackColor ? BackColor : Theme.Panel, 0, 0, Width, Height);
    }
}
