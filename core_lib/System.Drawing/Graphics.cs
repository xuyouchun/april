/*
 *  System.Drawing.dll
 *
 *  Graphics: draws into a Bitmap. Has a translation (origin) and a clip, both can be pushed and popped (Save/Restore). The shapes are drawn by the native part.
 */

import System;

using System;
using System.Collections;
using System.Runtime;


public class Graphics
{
    private Bitmap __bitmap;
    private Int32 __tx, __ty;                           // the origin of the coordinates (in the pixels of the bitmap)
    private Rectangle __clip;                           // in the pixels of the bitmap
    private Stack<Int32[]> __states = new Stack<Int32[]>();

    public Graphics(Bitmap bitmap)
    {
        __bitmap = bitmap;
        __clip = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
    }

    public Bitmap Bitmap => __bitmap;

    // The clip in the coordinates that are current (after the translation).
    public Rectangle Clip => new Rectangle(__clip.X - __tx, __clip.Y - __ty, __clip.Width, __clip.Height);

    public Void Translate(Int32 dx, Int32 dy)
    {
        __tx += dx;
        __ty += dy;
    }

    // Restricts the clip to the rectangle (the coordinates are the current ones).
    public Void IntersectClip(Rectangle r)
    {
        __clip = Rectangle.Intersect(__clip, new Rectangle(r.X + __tx, r.Y + __ty, r.Width, r.Height));
    }

    // Saves the translation and the clip.
    public Void Save()
    {
        __states.Push(new Int32[] { __tx, __ty, __clip.X, __clip.Y, __clip.Width, __clip.Height });
    }

    public Void Restore()
    {
        Int32[] s = __states.Pop();
        __tx = s[0];
        __ty = s[1];
        __clip = new Rectangle(s[2], s[3], s[4], s[5]);
    }

    private Rectangle Visible(Int32 x, Int32 y, Int32 width, Int32 height) =>
        Rectangle.Intersect(__clip, new Rectangle(x + __tx, y + __ty, width, height));

    public Void Clear(Color color)
    {
        Rectangle r = __clip;
        if (!r.IsEmpty)
            NativeDrawing.drawing_fill_rect(__bitmap.Pixels, __bitmap.PixelStride, r.X, r.Y, r.Width, r.Height, color.ToPremultiplied());
    }

    public Void FillRectangle(Color color, Int32 x, Int32 y, Int32 width, Int32 height)
    {
        Rectangle r = Visible(x, y, width, height);
        if (!r.IsEmpty && color.A != 0)
            NativeDrawing.drawing_fill_rect(__bitmap.Pixels, __bitmap.PixelStride, r.X, r.Y, r.Width, r.Height, color.ToPremultiplied());
    }

    public Void FillRectangle(Brush brush, Int32 x, Int32 y, Int32 width, Int32 height)
    {
        if (brush is SolidBrush)
        {
            FillRectangle(((SolidBrush)brush).Color, x, y, width, height);
        }
        else if (brush is LinearGradientBrush)
        {
            LinearGradientBrush g = (LinearGradientBrush)brush;
            Rectangle r = Visible(x, y, width, height);
            if (r.IsEmpty)
                return;

            // The gradient runs over the whole area, so only the part inside the clip is drawn, offset the colors at its ends.
            Int32 total = g.Vertical ? height : width;
            Int32 offset = g.Vertical ? r.Y - (y + __ty) : r.X - (x + __tx);
            Int32 length = g.Vertical ? r.Height : r.Width;
            Single t0 = total <= 1 ? 0 : (Single)offset / (total - 1);
            Single t1 = total <= 1 ? 0 : (Single)(offset + length - 1) / (total - 1);

            NativeDrawing.drawing_fill_gradient(__bitmap.Pixels, __bitmap.PixelStride, r.X, r.Y, r.Width, r.Height, g.Color0.Lerp(g.Color1, t0).ToPremultiplied(),
                                                g.Color0.Lerp(g.Color1, t1).ToPremultiplied(), g.Vertical ? 1 : 0);
        }
        else
        {
            throw new NotSupportedException("the kind of the brush");
        }
    }

    public Void FillRectangle(Brush brush, Rectangle r) => FillRectangle(brush, r.X, r.Y, r.Width, r.Height);

    // The outline of a rectangle (the pen widths are whole pixels, inside the rectangle).
    public Void DrawRectangle(Pen pen, Int32 x, Int32 y, Int32 width, Int32 height)
    {
        Int32 w = Math.Max(1, (Int32)(pen.Width + 0.5f));
        if (width <= 0 || height <= 0)
            return;

        if (width <= 2 * w || height <= 2 * w)
        {
            FillRectangle(pen.Color, x, y, width, height);
            return;
        }

        FillRectangle(pen.Color, x, y, width, w);
        FillRectangle(pen.Color, x, y + height - w, width, w);
        FillRectangle(pen.Color, x, y + w, w, height - 2 * w);
        FillRectangle(pen.Color, x + width - w, y + w, w, height - 2 * w);
    }

    public Void DrawRectangle(Pen pen, Rectangle r) => DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);

    public Void FillRoundedRectangle(Color color, Single x, Single y, Single width, Single height, Single radius)
    {
        if (__clip.IsEmpty || color.A == 0)
            return;

        NativeDrawing.drawing_round_rect(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x + __tx, y + __ty, width, height,
                                         radius, 0, color.ToPremultiplied());
    }

    public Void DrawRoundedRectangle(Pen pen, Single x, Single y, Single width, Single height, Single radius)
    {
        if (__clip.IsEmpty || pen.Color.A == 0)
            return;

        NativeDrawing.drawing_round_rect(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x + __tx, y + __ty, width, height,
                                         radius, Math.Max(pen.Width, 0.01f), pen.Color.ToPremultiplied());
    }

    public Void FillEllipse(Color color, Single x, Single y, Single width, Single height)
    {
        if (__clip.IsEmpty || color.A == 0)
            return;

        NativeDrawing.drawing_ellipse(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x + __tx, y + __ty, width, height, 0,
                                      color.ToPremultiplied());
    }

    public Void DrawEllipse(Pen pen, Single x, Single y, Single width, Single height)
    {
        if (__clip.IsEmpty || pen.Color.A == 0)
            return;

        NativeDrawing.drawing_ellipse(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x + __tx, y + __ty, width, height,
                                      Math.Max(pen.Width, 0.01f), pen.Color.ToPremultiplied());
    }

    // A line. A pen of the width 1 is a line of one pixel (antialiased if asked); thicker ones are drawn as a filled polygon of pixels (axis-aligned lines exactly).
    public Void DrawLine(Pen pen, Int32 x0, Int32 y0, Int32 x1, Int32 y1) => DrawLine(pen, x0, y0, x1, y1, false);

    public Void DrawLine(Pen pen, Int32 x0, Int32 y0, Int32 x1, Int32 y1, Boolean antialias)
    {
        if (__clip.IsEmpty || pen.Color.A == 0)
            return;

        Int32 w = Math.Max(1, (Int32)(pen.Width + 0.5f));
        UInt32 color = pen.Color.ToPremultiplied();

        if (w > 1 && (x0 == x1 || y0 == y1))
        {
            // A rectangle of that width around the axis.
            Int32 h = w / 2;
            if (x0 == x1)
                FillRectangle(pen.Color, x0 - h, Math.Min(y0, y1), w, Math.Abs(y1 - y0) + 1);
            else
                FillRectangle(pen.Color, Math.Min(x0, x1), y0 - h, Math.Abs(x1 - x0) + 1, w);

            return;
        }

        if (w > 1)
        {
            // A diagonal thick line: the lines side by side, shifted along the shorter axis.
            Boolean steep = Math.Abs(y1 - y0) > Math.Abs(x1 - x0);
            for (Int32 i = 0; i < w; i++)
            {
                Int32 d = i - w / 2;
                if (steep)
                    NativeDrawing.drawing_draw_line(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x0 + __tx + d, y0 + __ty,
                                                    x1 + __tx + d, y1 + __ty, color, antialias ? 1 : 0);
                else
                    NativeDrawing.drawing_draw_line(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x0 + __tx, y0 + __ty + d,
                                                    x1 + __tx, y1 + __ty + d, color, antialias ? 1 : 0);
            }
            return;
        }

        NativeDrawing.drawing_draw_line(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x0 + __tx, y0 + __ty, x1 + __tx,
                                        y1 + __ty, color, antialias ? 1 : 0);
    }

    // Draws a bitmap with its upper left corner at (x, y), the pixels blended over (opacity 0..255).
    public Void DrawImage(Bitmap image, Int32 x, Int32 y) => DrawImage(image, x, y, 255);

    public Void DrawImage(Bitmap image, Int32 x, Int32 y, Int32 opacity)
    {
        Rectangle r = Visible(x, y, image.Width, image.Height);
        if (r.IsEmpty)
            return;

        Int32 sx = r.X - (x + __tx), sy = r.Y - (y + __ty);
        Ptr src = image.Pixels + (Int64)(sy * image.Width + sx) * 4;
        Ptr dst = __bitmap.Pixels + (Int64)(r.Y * __bitmap.Width + r.X) * 4;

        NativeDrawing.drawing_blit(dst, __bitmap.PixelStride, src, image.PixelStride, r.Width, r.Height, 1, opacity);
    }

    // Draws a bitmap scaled to the rectangle.
    public Void DrawImage(Bitmap image, Rectangle target, Boolean smooth)
    {
        if (target.Width == image.Width && target.Height == image.Height)
        {
            DrawImage(image, target.X, target.Y);
            return;
        }

        using (Bitmap scaled = image.Scale(target.Width, target.Height, smooth))
            DrawImage(scaled, target.X, target.Y);
    }

    // Draws a text of one line with the upper left corner at (x, y). Returns the width.
    public Int32 DrawString(String text, Font font, Color color, Int32 x, Int32 y)
    {
        Int32 count;
        UInt32[] points = NativeDrawing.CodePoints(text, out count);
        if (count == 0)
            return 0;

        if (__clip.IsEmpty || color.A == 0)
            return font.MeasureWidth(text);

        return NativeDrawing.drawing_draw_text(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, font.Handle,
                                               Ptr.AddressOf(points), count, x + __tx, y + __ty + font.Ascent, color.ToPremultiplied());
    }

    public Size MeasureString(String text, Font font) => new Size(font.MeasureWidth(text), font.Height);
}
