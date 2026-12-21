/*
 *  System.Drawing.dll
 *
 *  PathRaster: the pixels of a path. The coverage of each pixel is the signed area of the shapes that are over it (what the edges that are left of the pixel add up
 *  to), as in the rasterizers of the glyphs: exact, one pass, no sampling. The outline of a line (Stroke) is a list of shapes that all go round the same way, so
 *  where they overlap the coverage is one.
 */

using System;
using System.Collections;


internal static class PathRaster
{
    // The coverage of the shapes of the path, in a buffer of the rows of `stride` (w + 2) numbers: the numbers are the changes of the sum along a row, so Resolve
    // adds them up. The points are relative to the upper left corner of the buffer; what is left of it counts at its first column, what is right of it is cut.
    public static float[] Accumulate(GraphicsPath path, float dx, float dy, int w, int h)
    {
        int stride = w + 2;
        float[] a = new float[stride * h];

        for (int i = 0; i < path.Count; i++)
        {
            List<PointF> part = path.Points(i);
            int n = part.Count;
            if (n < 2)
                continue;

            for (int k = 0; k < n; k++)
            {
                PointF p = part[k], q = part[(k + 1) % n];
                Edge(a, stride, w, h, p.X + dx, p.Y + dy, q.X + dx, q.Y + dy);
            }
        }

        return a;
    }

    // The coverage 0 to 255 of a pixel of the row r from the numbers, adding them up along the row.
    public static void Resolve(float[] a, int stride, int w, int row, int[] coverage)
    {
        float sum = 0;
        int start = row * stride;

        for (int x = 0; x < w; x++)
        {
            sum += a[start + x];
            float c = Math.Abs(sum);
            coverage[x] = c >= 1 ? 255 : (int)(c * 255 + 0.5f);
        }
    }

    private static void Edge(float[] a, int stride, int w, int h, float x0, float y0, float x1, float y1)
    {
        if (y0 == y1)
            return;

        float dir = 1;
        if (y0 > y1)
        {
            float t = x0; x0 = x1; x1 = t;
            t = y0; y0 = y1; y1 = t;
            dir = -1;
        }

        if (y1 <= 0 || y0 >= h)
            return;

        float dxdy = (x1 - x0) / (y1 - y0);
        float x = x0;
        if (y0 < 0)
            x -= y0 * dxdy;

        int ys = Math.Max(0, (int)Math.Floor(y0));
        int ye = Math.Min(h, (int)Math.Ceiling(y1));

        for (int y = ys; y < ye; y++)
        {
            int row = y * stride;
            float top = Math.Max((float)y, y0), bottom = Math.Min((float)(y + 1), y1);
            float dy = bottom - top;
            float xnext = x + dxdy * dy;
            float d = dy * dir;

            float xa = x < xnext ? x : xnext, xb = x < xnext ? xnext : x;

            // What is outside of the buffer is cut: left of it the edge is at the first column, right of it at the last one.
            if (xa < 0) xa = 0;
            if (xb < 0) xb = 0;
            if (xa > w) xa = w;
            if (xb > w) xb = w;

            float xaFloor = (float)Math.Floor(xa);
            int xai = (int)xaFloor;
            float xbCeil = (float)Math.Ceiling(xb);
            int xbi = (int)xbCeil;

            if (xbi <= xai + 1)
            {
                float xmf = 0.5f * (xa + xb) - xaFloor;
                a[row + xai] += d - d * xmf;
                a[row + xai + 1] += d * xmf;
            }
            else
            {
                float s = 1 / (xb - xa);
                float xaf = xa - xaFloor;
                float a0 = 0.5f * s * (1 - xaf) * (1 - xaf);
                float xbf = xb - xbCeil + 1;
                float am = 0.5f * s * xbf * xbf;

                a[row + xai] += d * a0;

                if (xbi == xai + 2)
                {
                    a[row + xai + 1] += d * (1 - a0 - am);
                }
                else
                {
                    float a1 = s * (1.5f - xaf);
                    a[row + xai + 1] += d * (a1 - a0);

                    for (int xi = xai + 2; xi < xbi - 1; xi++)
                        a[row + xi] += d * s;

                    float a2 = a1 + (xbi - xai - 3) * s;
                    a[row + xbi - 1] += d * (1 - a2 - am);
                }

                a[row + xbi] += d * am;
            }

            x = xnext;
        }
    }

    // The outline of the lines of the path as shapes (all going round the same way): a quadrilateral for each line, a triangle that fills the gap at each
    // corner, a disc at the corners that are sharp and at the ends of the lines when they are round.
    public static GraphicsPath Stroke(GraphicsPath path, float width, bool roundCaps)
    {
        GraphicsPath result = new GraphicsPath();
        float half = Math.Max(width, 0.01f) / 2;

        for (int i = 0; i < path.Count; i++)
        {
            List<PointF> part = path.Points(i);
            bool closed = path.IsClosed(i);

            // The points without the ones that repeat.
            List<PointF> p = new List<PointF>();
            for (int k = 0; k < part.Count; k++)
            {
                if (p.Count == 0 || Math.Abs(part[k].X - p[p.Count - 1].X) > 0.0001f || Math.Abs(part[k].Y - p[p.Count - 1].Y) > 0.0001f)
                    p.Add(part[k]);
            }

            if (closed && p.Count > 1 && Math.Abs(p[0].X - p[p.Count - 1].X) < 0.0001f && Math.Abs(p[0].Y - p[p.Count - 1].Y) < 0.0001f)
                p.RemoveAt(p.Count - 1);

            if (p.Count == 1)
            {
                if (roundCaps)
                    Disc(result, p[0].X, p[0].Y, half);

                continue;
            }

            int count = p.Count;
            int lines = closed ? count : count - 1;

            for (int k = 0; k < lines; k++)
            {
                PointF a = p[k], b = p[(k + 1) % count];
                float lx = b.X - a.X, ly = b.Y - a.Y;
                float len = MathF.Sqrt(lx * lx + ly * ly);
                float nx = -ly / len * half, ny = lx / len * half;

                Quad(result, a.X + nx, a.Y + ny, b.X + nx, b.Y + ny, b.X - nx, b.Y - ny, a.X - nx, a.Y - ny);

                // The corner at the end of this line (when a line follows).
                if (closed || k + 2 <= count - 1)
                {
                    PointF c = p[(k + 2) % count];
                    float mx = c.X - b.X, my = c.Y - b.Y;
                    float mlen = MathF.Sqrt(mx * mx + my * my);
                    float mnx = -my / mlen * half, mny = mx / mlen * half;

                    // The outer side of the turn: the triangle between the two ends of the sides.
                    float cross = lx * my - ly * mx;
                    if (cross > 0)
                        Triangle(result, b.X, b.Y, b.X - nx, b.Y - ny, b.X - mnx, b.Y - mny);
                    else if (cross < 0)
                        Triangle(result, b.X, b.Y, b.X + nx, b.Y + ny, b.X + mnx, b.Y + mny);

                    float dot = (lx * mx + ly * my) / (len * mlen);
                    if (dot < 0.86f)
                        Disc(result, b.X, b.Y, half);
                }
            }

            if (roundCaps && !closed)
            {
                Disc(result, p[0].X, p[0].Y, half);
                Disc(result, p[count - 1].X, p[count - 1].Y, half);
            }
        }

        return result;
    }

    // A shape that goes round the way of the clock on the screen (the sign of the area is positive).
    private static void Quad(GraphicsPath path, float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3)
    {
        float area = (x0 * y1 - x1 * y0) + (x1 * y2 - x2 * y1) + (x2 * y3 - x3 * y2) + (x3 * y0 - x0 * y3);

        if (area >= 0)
            path.AddPolygon(new float[] { x0, y0, x1, y1, x2, y2, x3, y3 });
        else
            path.AddPolygon(new float[] { x3, y3, x2, y2, x1, y1, x0, y0 });
    }

    private static void Triangle(GraphicsPath path, float x0, float y0, float x1, float y1, float x2, float y2)
    {
        float area = (x0 * y1 - x1 * y0) + (x1 * y2 - x2 * y1) + (x2 * y0 - x0 * y2);

        if (area >= 0)
            path.AddPolygon(new float[] { x0, y0, x1, y1, x2, y2 });
        else
            path.AddPolygon(new float[] { x2, y2, x1, y1, x0, y0 });
    }

    private static void Disc(GraphicsPath path, float cx, float cy, float r)
    {
        path.AddEllipse(cx, cy, r, r);
    }
}
