/*
 *  System.Drawing.dll
 *
 *  Graphics: draws into a Bitmap. Has a translation (origin) and a clip, both can be pushed and popped (Save/Restore). The shapes are drawn by the native part.
 */

using System;
using System.Collections;
using System.Runtime;


public class Graphics
{
    private Bitmap __bitmap;
    private int __tx, __ty;                           // the origin of the coordinates (in the pixels of the bitmap)
    private Rectangle __clip;                           // in the pixels of the bitmap
    private Stack<int[]> __states = new Stack<int[]>();

    public Graphics(Bitmap bitmap)
    {
        __bitmap = bitmap;
        __clip = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
    }

    public Bitmap Bitmap => __bitmap;

    // The clip in the coordinates that are current (after the translation).
    public Rectangle Clip => new Rectangle(__clip.X - __tx, __clip.Y - __ty, __clip.Width, __clip.Height);

    public void Translate(int dx, int dy)
    {
        __tx += dx;
        __ty += dy;
    }

    // Restricts the clip to the rectangle (the coordinates are the current ones).
    public void IntersectClip(Rectangle r)
    {
        __clip = Rectangle.Intersect(__clip, new Rectangle(r.X + __tx, r.Y + __ty, r.Width, r.Height));
    }

    // Saves the translation and the clip.
    public void Save()
    {
        __states.Push(new int[] { __tx, __ty, __clip.X, __clip.Y, __clip.Width, __clip.Height });
    }

    public void Restore()
    {
        int[] s = __states.Pop();
        __tx = s[0];
        __ty = s[1];
        __clip = new Rectangle(s[2], s[3], s[4], s[5]);
    }

    private Rectangle Visible(int x, int y, int width, int height) =>
        Rectangle.Intersect(__clip, new Rectangle(x + __tx, y + __ty, width, height));

    public void Clear(Color color)
    {
        Rectangle r = __clip;
        if (!r.IsEmpty)
            NativeDrawing.DrawingFillRect(__bitmap.Pixels, __bitmap.PixelStride, r.X, r.Y, r.Width, r.Height, color.ToPremultiplied());
    }

    public void FillRectangle(Color color, int x, int y, int width, int height)
    {
        Rectangle r = Visible(x, y, width, height);
        if (!r.IsEmpty && color.A != 0)
            NativeDrawing.DrawingFillRect(__bitmap.Pixels, __bitmap.PixelStride, r.X, r.Y, r.Width, r.Height, color.ToPremultiplied());
    }

    public void FillRectangle(Brush brush, int x, int y, int width, int height)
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
            int total = g.Vertical ? height : width;
            int offset = g.Vertical ? r.Y - (y + __ty) : r.X - (x + __tx);
            int length = g.Vertical ? r.Height : r.Width;
            float t0 = total <= 1 ? 0 : (float)offset / (total - 1);
            float t1 = total <= 1 ? 0 : (float)(offset + length - 1) / (total - 1);

            NativeDrawing.DrawingFillGradient(__bitmap.Pixels, __bitmap.PixelStride, r.X, r.Y, r.Width, r.Height, g.Color0.Lerp(g.Color1, t0).ToPremultiplied(),
                                                g.Color0.Lerp(g.Color1, t1).ToPremultiplied(), g.Vertical ? 1 : 0);
        }
        else
        {
            throw new NotSupportedException("the kind of the brush");
        }
    }

    public void FillRectangle(Brush brush, Rectangle r) => FillRectangle(brush, r.X, r.Y, r.Width, r.Height);

    // The outline of a rectangle (the pen widths are whole pixels, inside the rectangle).
    public void DrawRectangle(Pen pen, int x, int y, int width, int height)
    {
        int w = Math.Max(1, (int)(pen.Width + 0.5f));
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

    public void DrawRectangle(Pen pen, Rectangle r) => DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);

    public void FillRoundedRectangle(Color color, float x, float y, float width, float height, float radius)
    {
        if (__clip.IsEmpty || color.A == 0)
            return;

        NativeDrawing.DrawingRoundRect(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x + __tx, y + __ty, width, height,
                                         radius, 0, color.ToPremultiplied());
    }

    public void DrawRoundedRectangle(Pen pen, float x, float y, float width, float height, float radius)
    {
        if (__clip.IsEmpty || pen.Color.A == 0)
            return;

        NativeDrawing.DrawingRoundRect(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x + __tx, y + __ty, width, height,
                                         radius, Math.Max(pen.Width, 0.01f), pen.Color.ToPremultiplied());
    }

    public void FillEllipse(Color color, float x, float y, float width, float height)
    {
        if (__clip.IsEmpty || color.A == 0)
            return;

        NativeDrawing.DrawingEllipse(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x + __tx, y + __ty, width, height, 0,
                                      color.ToPremultiplied());
    }

    public void DrawEllipse(Pen pen, float x, float y, float width, float height)
    {
        if (__clip.IsEmpty || pen.Color.A == 0)
            return;

        NativeDrawing.DrawingEllipse(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x + __tx, y + __ty, width, height,
                                      Math.Max(pen.Width, 0.01f), pen.Color.ToPremultiplied());
    }

    // A line. A pen of the width 1 is a line of one pixel (antialiased if asked); thicker ones are drawn as a filled polygon of pixels (axis-aligned lines exactly).
    public void DrawLine(Pen pen, int x0, int y0, int x1, int y1) => DrawLine(pen, x0, y0, x1, y1, false);

    public void DrawLine(Pen pen, int x0, int y0, int x1, int y1, bool antialias)
    {
        if (__clip.IsEmpty || pen.Color.A == 0)
            return;

        int w = Math.Max(1, (int)(pen.Width + 0.5f));
        uint color = pen.Color.ToPremultiplied();

        if (w > 1 && (x0 == x1 || y0 == y1))
        {
            // A rectangle of that width around the axis.
            int h = w / 2;
            if (x0 == x1)
                FillRectangle(pen.Color, x0 - h, Math.Min(y0, y1), w, Math.Abs(y1 - y0) + 1);
            else
                FillRectangle(pen.Color, Math.Min(x0, x1), y0 - h, Math.Abs(x1 - x0) + 1, w);

            return;
        }

        if (w > 1)
        {
            // A diagonal thick line: the lines side by side, shifted along the shorter axis.
            bool steep = Math.Abs(y1 - y0) > Math.Abs(x1 - x0);
            for (int i = 0; i < w; i++)
            {
                int d = i - w / 2;
                if (steep)
                    NativeDrawing.DrawingDrawLine(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x0 + __tx + d, y0 + __ty,
                                                    x1 + __tx + d, y1 + __ty, color, antialias ? 1 : 0);
                else
                    NativeDrawing.DrawingDrawLine(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x0 + __tx, y0 + __ty + d,
                                                    x1 + __tx, y1 + __ty + d, color, antialias ? 1 : 0);
            }
            return;
        }

        NativeDrawing.DrawingDrawLine(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, x0 + __tx, y0 + __ty, x1 + __tx,
                                        y1 + __ty, color, antialias ? 1 : 0);
    }

    // Fills the shapes of a path (the shapes that go round the same way are one, a shape that goes round the other way is a hole). The edges are antialiased.
    public void FillPath(Color color, GraphicsPath path)
    {
        if (__clip.IsEmpty || color.A == 0 || path.IsEmpty)
            return;

        RectangleF b = path.GetBounds();
        int x0 = Math.Max(__clip.X, (int)Math.Floor(b.X + __tx)), y0 = Math.Max(__clip.Y, (int)Math.Floor(b.Y + __ty));
        int x1 = Math.Min(__clip.X + __clip.Width, (int)Math.Ceiling(b.Right + __tx)), y1 = Math.Min(__clip.Y + __clip.Height, (int)Math.Ceiling(b.Bottom + __ty));
        int w = x1 - x0, h = y1 - y0;

        if (w <= 0 || h <= 0)
            return;

        float[] acc = PathRaster.Accumulate(path, __tx - x0, __ty - y0, w, h);
        int[] coverage = new int[w];
        uint source = color.ToPremultiplied();
        long sa = (long)(source >> 24), sr = (long)((source >> 16) & 0xFF), sg = (long)((source >> 8) & 0xFF), sb = (long)(source & 0xFF);

        for (int row = 0; row < h; row++)
        {
            PathRaster.Resolve(acc, w + 2, w, row, coverage);

            for (int x = 0; x < w; x++)
            {
                long c = coverage[x];
                if (c == 0)
                    continue;

                // source over destination, the source scaled by the coverage (premultiplied pixels).
                long dst = (long)__bitmap.GetRaw(x0 + x, y0 + row);
                long inv = 255 - (sa * c + 127) / 255;
                long da = (dst >> 24) & 0xFF, dr = (dst >> 16) & 0xFF, dg = (dst >> 8) & 0xFF, db = dst & 0xFF;
                long ra = Math.Min(255L, (sa * c + 127) / 255 + (da * inv + 127) / 255);
                long rr = Math.Min(255L, (sr * c + 127) / 255 + (dr * inv + 127) / 255);
                long rg = Math.Min(255L, (sg * c + 127) / 255 + (dg * inv + 127) / 255);
                long rb = Math.Min(255L, (sb * c + 127) / 255 + (db * inv + 127) / 255);

                __bitmap.SetRaw(x0 + x, y0 + row, (uint)((ra << 24) | (rr << 16) | (rg << 8) | rb));
            }
        }
    }

    // The lines of a path drawn with the pen (width in pixels, antialiased, the corners are filled). roundCaps: the ends of the lines are round.
    public void DrawPath(Pen pen, GraphicsPath path) => DrawPath(pen, path, true);

    public void DrawPath(Pen pen, GraphicsPath path, bool roundCaps)
    {
        if (pen.Color.A == 0 || path.IsEmpty)
            return;

        FillPath(pen.Color, PathRaster.Stroke(path, pen.Width, roundCaps));
    }

    // Draws a bitmap with its upper left corner at (x, y), the pixels blended over (opacity 0..255).
    public void DrawImage(Bitmap image, int x, int y) => DrawImage(image, x, y, 255);

    public void DrawImage(Bitmap image, int x, int y, int opacity)
    {
        Rectangle r = Visible(x, y, image.Width, image.Height);
        if (r.IsEmpty)
            return;

        int sx = r.X - (x + __tx), sy = r.Y - (y + __ty);
        Ptr src = image.Pixels + (long)(sy * image.Width + sx) * 4;
        Ptr dst = __bitmap.Pixels + (long)(r.Y * __bitmap.Width + r.X) * 4;

        NativeDrawing.DrawingBlit(dst, __bitmap.PixelStride, src, image.PixelStride, r.Width, r.Height, 1, opacity);
    }

    // Draws a bitmap scaled to the rectangle.
    public void DrawImage(Bitmap image, Rectangle target, bool smooth)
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
    public int DrawString(string text, Font font, Color color, int x, int y)
    {
        int count;
        uint[] points = NativeDrawing.CodePoints(text, out count);
        if (count == 0)
            return 0;

        if (__clip.IsEmpty || color.A == 0)
            return font.MeasureWidth(text);

        return NativeDrawing.DrawingDrawText(__bitmap.Pixels, __bitmap.PixelStride, __clip.X, __clip.Y, __clip.Width, __clip.Height, font.Handle,
                                               Ptr.AddressOf(points), count, x + __tx, y + __ty + font.Ascent, color.ToPremultiplied());
    }

    public Size MeasureString(string text, Font font) => new Size(font.MeasureWidth(text), font.Height);
}
