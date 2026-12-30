/*
 *  System.Forms.dll
 *
 *  PictureBox: shows a Bitmap (usually a resource of the form: `image: @logo`).
 */

using System;
using System.Drawing;
using System.Forms.Platform;

public enum ImageMode : int
{
    Normal,     // at its size, at the top left corner
    Center,     // at its size, in the middle
    Stretch,    // as big as the control (the proportions are lost)
    Zoom,       // as big as fits in the control, with its proportions, in the middle
}

public class PictureBox : Control
{
    public override IconKind DefaultIcon => IconKind.CtlPictureBox;

    private Bitmap? __image;
    private ImageMode __mode = ImageMode.Zoom;
    private Bitmap? __scaled;           // the image at the size that was drawn last (a big image is not scaled again at every paint)
    private Bitmap? __scaledOf;
    private int __scaledWidth, __scaledHeight;

    public PictureBox() { }

    public override bool NeedsDesignFrame => __image == null;

    [Property("The image that the control shows (a resource of the .res file of the form, @name).", Category = "Appearance")]
    public Bitmap? Image
    {
        get => __image;
        set { __image = value; RequestLayout(); Invalidate(); }
    }

    [Property("How the image is put in the control: at its size, in the middle, stretched, or zoomed with its proportions.", Category = "Appearance")]
    public ImageMode SizeMode
    {
        get => __mode;
        set { __mode = value; Invalidate(); }
    }

    public override Size GetPreferredSize()
    {
        if (__image == null)
            return Size;

        Thickness p = Padding;
        return new Size(__image.Width + p.Horizontal, __image.Height + p.Vertical);
    }

    public override void OnPaint(Graphics g)
    {
        base.OnPaint(g);

        if (__image == null)
            return;

        Rectangle area = ContentRectangle;
        int w = __image.Width;
        int h = __image.Height;
        if (w <= 0 || h <= 0 || area.Width <= 0 || area.Height <= 0)
            return;

        switch (__mode)
        {
            case ImageMode.Normal:
                g.DrawImage(__image, area.X, area.Y);
                break;
            case ImageMode.Center:
                g.DrawImage(__image, area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2);
                break;
            case ImageMode.Stretch:
                DrawScaled(g, area);
                break;
            default:
            {
                int tw = area.Width;
                int th = tw * h / w;
                if (th > area.Height)
                {
                    th = area.Height;
                    tw = th * w / h;
                }

                DrawScaled(g, new Rectangle(area.X + (area.Width - tw) / 2, area.Y + (area.Height - th) / 2, tw, th));
                break;
            }
        }
    }

    // The image in the rectangle: a scaled copy is kept for the next paint (the same image at the same size is drawn from it).
    private void DrawScaled(Graphics g, Rectangle to)
    {
        if (to.Width <= 0 || to.Height <= 0)
            return;

        if (to.Width == __image!.Width && to.Height == __image.Height)
        {
            g.DrawImage(__image, to.X, to.Y);
            return;
        }

        if (__scaled == null || __scaledOf != __image || __scaledWidth != to.Width || __scaledHeight != to.Height)
        {
            Bitmap copy = new Bitmap(to.Width, to.Height);
            Graphics cg = new Graphics(copy);
            cg.DrawImage(__image, new Rectangle(0, 0, to.Width, to.Height), true);
            __scaled = copy;
            __scaledOf = __image;
            __scaledWidth = to.Width;
            __scaledHeight = to.Height;
        }

        g.DrawImage(__scaled, to.X, to.Y);
    }
}
