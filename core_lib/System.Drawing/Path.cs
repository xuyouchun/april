/*
 *  System.Drawing.dll
 *
 *  GraphicsPath: lines and curves, made of sub-paths. The curves are cut to short lines when they are added, so a path is a list of polylines (closed or not).
 *  Graphics.FillPath fills the polylines, Graphics.DrawPath draws their outlines with a pen.
 *
 *  The shapes that this class makes (AddRectangle, AddRoundedRectangle, AddEllipse, AddArc) go round in the direction of the clock on the screen, so the shapes that
 *  overlap are one shape. A hole is a shape that goes round the other way (AddPolygon with the points reversed).
 */

using System;
using System.Collections;


public class GraphicsPath
{
    private List<List<PointF>> __parts = new List<List<PointF>>();
    private List<bool> __closed = new List<bool>();

    // The number of short lines that make a curve of a quarter of a circle.
    private const int QuarterSteps = 6;

    public GraphicsPath() { }

    // The sub-paths.
    public int Count => __parts.Count;
    public bool IsEmpty => __parts.Count == 0;

    public List<PointF> Points(int index) => __parts[index];
    public bool IsClosed(int index) => __closed[index];

    public void Clear()
    {
        __parts.Clear();
        __closed.Clear();
    }

    // Starts a sub-path at the point.
    public void MoveTo(float x, float y)
    {
        List<PointF> part = new List<PointF>();
        part.Add(new PointF(x, y));
        __parts.Add(part);
        __closed.Add(false);
    }

    // A line from the last point (the sub-path starts here when there is none).
    public void LineTo(float x, float y)
    {
        if (__parts.Count == 0 || __closed[__parts.Count - 1])
        {
            // After a closed sub-path the next one starts where that one started.
            if (__parts.Count == 0)
            {
                MoveTo(x, y);
                return;
            }

            PointF start = __parts[__parts.Count - 1][0];
            MoveTo(start.X, start.Y);
        }

        __parts[__parts.Count - 1].Add(new PointF(x, y));
    }

    private PointF Last()
    {
        List<PointF> part = __parts[__parts.Count - 1];
        return part[part.Count - 1];
    }

    // A cubic curve from the last point.
    public void CubicTo(float x1, float y1, float x2, float y2, float x3, float y3)
    {
        if (__parts.Count == 0)
            MoveTo(x1, y1);

        PointF p0 = Last();
        int steps = 12;

        for (int i = 1; i <= steps; i++)
        {
            float t = (float)i / steps, u = 1 - t;
            float a = u * u * u, b = 3 * u * u * t, c = 3 * u * t * t, d = t * t * t;
            LineTo(a * p0.X + b * x1 + c * x2 + d * x3, a * p0.Y + b * y1 + c * y2 + d * y3);
        }
    }

    // A curve with one control point.
    public void QuadTo(float x1, float y1, float x2, float y2)
    {
        PointF p0 = Last();
        CubicTo(p0.X + (x1 - p0.X) * 2 / 3, p0.Y + (y1 - p0.Y) * 2 / 3, x2 + (x1 - x2) * 2 / 3, y2 + (y1 - y2) * 2 / 3, x2, y2);
    }

    // The sub-path goes back to its first point.
    public void Close()
    {
        if (__parts.Count > 0)
            __closed[__parts.Count - 1] = true;
    }

    // An arc of a circle: the angles are in degrees, 0 is to the right, and a positive sweep goes round in the direction of the clock on the screen. The arc is
    // joined to the last point with a line (it starts a sub-path when there is none).
    public void ArcTo(float cx, float cy, float radius, float startDegrees, float sweepDegrees)
    {
        ArcTo(cx, cy, radius, radius, startDegrees, sweepDegrees);
    }

    public void ArcTo(float cx, float cy, float rx, float ry, float startDegrees, float sweepDegrees)
    {
        int steps = Math.Max(2, (int)(Math.Abs(sweepDegrees) / 90 * QuarterSteps + 0.999f));
        for (int i = 0; i <= steps; i++)
        {
            float a = (startDegrees + sweepDegrees * i / steps) * 3.14159265f / 180;
            float x = cx + rx * MathF.Cos(a), y = cy + ry * MathF.Sin(a);

            if (i == 0 && (__parts.Count == 0 || __closed[__parts.Count - 1]))
                MoveTo(x, y);
            else
                LineTo(x, y);
        }
    }

    public void AddRectangle(float x, float y, float width, float height)
    {
        MoveTo(x, y);
        LineTo(x + width, y);
        LineTo(x + width, y + height);
        LineTo(x, y + height);
        Close();
    }

    public void AddRoundedRectangle(float x, float y, float width, float height, float radius)
    {
        float r = Math.Min(radius, Math.Min(width, height) / 2);
        if (r <= 0)
        {
            AddRectangle(x, y, width, height);
            return;
        }

        MoveTo(x + r, y);
        LineTo(x + width - r, y);
        ArcTo(x + width - r, y + r, r, -90, 90);
        LineTo(x + width, y + height - r);
        ArcTo(x + width - r, y + height - r, r, 0, 90);
        LineTo(x + r, y + height);
        ArcTo(x + r, y + height - r, r, 90, 90);
        LineTo(x, y + r);
        ArcTo(x + r, y + r, r, 180, 90);
        Close();
    }

    public void AddEllipse(float cx, float cy, float rx, float ry)
    {
        ArcTo(cx, cy, rx, ry, 0, 359.99f);
        Close();
    }

    public void AddPolygon(float[] xy)
    {
        for (int i = 0; i + 1 < xy.Length; i += 2)
        {
            if (i == 0)
                MoveTo(xy[0], xy[1]);
            else
                LineTo(xy[i], xy[i + 1]);
        }

        Close();
    }

    // The bounds of all the points.
    public RectangleF GetBounds()
    {
        float x0 = 0, y0 = 0, x1 = 0, y1 = 0;
        bool first = true;

        for (int i = 0; i < __parts.Count; i++)
        {
            List<PointF> part = __parts[i];
            for (int k = 0; k < part.Count; k++)
            {
                PointF p = part[k];
                if (first)
                {
                    x0 = x1 = p.X;
                    y0 = y1 = p.Y;
                    first = false;
                }
                else
                {
                    x0 = Math.Min(x0, p.X);
                    y0 = Math.Min(y0, p.Y);
                    x1 = Math.Max(x1, p.X);
                    y1 = Math.Max(y1, p.Y);
                }
            }
        }

        return new RectangleF(x0, y0, x1 - x0, y1 - y0);
    }
}
