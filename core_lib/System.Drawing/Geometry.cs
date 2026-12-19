/*
 *  System.Drawing.dll
 *
 *  Point, Size, Rectangle and their Single forms.
 */

import System;

using System;


public struct Point : IEquatable<Point>, IStringable
{
    public int X, Y;

    public Point(int x, int y) { X = x; Y = y; }

    public static Point Empty => new Point(0, 0);

    public Point Offset(int dx, int dy) => new Point(X + dx, Y + dy);

    public static Point operator +(Point p, Size s) => new Point(p.X + s.Width, p.Y + s.Height);
    public static Point operator -(Point p, Size s) => new Point(p.X - s.Width, p.Y - s.Height);
    public static bool operator ==(Point a, Point b) => a.X == b.X && a.Y == b.Y;
    public static bool operator !=(Point a, Point b) => a.X != b.X || a.Y != b.Y;

    public bool Equals(Point other) => X == other.X && Y == other.Y;
    public bool Equals(object? other) => other is Point && Equals((Point)other);
    public int GetHashCode() => X * 397 ^ Y;
    public string ToString() => "{X=" + X + ", Y=" + Y + "}";
}

public struct PointF : IStringable
{
    public float X, Y;

    public PointF(float x, float y) { X = x; Y = y; }

    public string ToString() => "{X=" + X + ", Y=" + Y + "}";
}

public struct Size : IEquatable<Size>, IStringable
{
    public int Width, Height;

    public Size(int width, int height) { Width = width; Height = height; }

    public static Size Empty => new Size(0, 0);
    public bool IsEmpty => Width == 0 && Height == 0;

    public static bool operator ==(Size a, Size b) => a.Width == b.Width && a.Height == b.Height;
    public static bool operator !=(Size a, Size b) => a.Width != b.Width || a.Height != b.Height;

    public bool Equals(Size other) => Width == other.Width && Height == other.Height;
    public bool Equals(object? other) => other is Size && Equals((Size)other);
    public int GetHashCode() => Width * 397 ^ Height;
    public string ToString() => "{Width=" + Width + ", Height=" + Height + "}";
}

public struct SizeF : IStringable
{
    public float Width, Height;

    public SizeF(float width, float height) { Width = width; Height = height; }

    public string ToString() => "{Width=" + Width + ", Height=" + Height + "}";
}

public struct Rectangle : IEquatable<Rectangle>, IStringable
{
    public int X, Y, Width, Height;

    public Rectangle(int x, int y, int width, int height) { X = x; Y = y; Width = width; Height = height; }
    public Rectangle(Point location, Size size) { X = location.X; Y = location.Y; Width = size.Width; Height = size.Height; }

    public static Rectangle Empty => new Rectangle(0, 0, 0, 0);

    public static Rectangle FromLTRB(int left, int top, int right, int bottom) => new Rectangle(left, top, right - left, bottom - top);

    public int Left => X;
    public int Top => Y;
    public int Right => X + Width;
    public int Bottom => Y + Height;
    public Point Location => new Point(X, Y);
    public Size Size => new Size(Width, Height);
    public bool IsEmpty => Width <= 0 || Height <= 0;

    public bool Contains(int x, int y) => x >= X && y >= Y && x < X + Width && y < Y + Height;
    public bool Contains(Point p) => Contains(p.X, p.Y);
    public bool Contains(Rectangle r) => r.X >= X && r.Y >= Y && r.Right <= Right && r.Bottom <= Bottom;

    public bool IntersectsWith(Rectangle r) => r.X < Right && X < r.Right && r.Y < Bottom && Y < r.Bottom;

    // The common part (an empty rectangle if there is none).
    public static Rectangle Intersect(Rectangle a, Rectangle b)
    {
        int x1 = Math.Max(a.X, b.X), y1 = Math.Max(a.Y, b.Y);
        int x2 = Math.Min(a.Right, b.Right), y2 = Math.Min(a.Bottom, b.Bottom);

        if (x2 <= x1 || y2 <= y1)
            return new Rectangle(0, 0, 0, 0);

        return new Rectangle(x1, y1, x2 - x1, y2 - y1);
    }

    // The smallest rectangle that contains both.
    public static Rectangle Union(Rectangle a, Rectangle b)
    {
        if (a.IsEmpty) return b;
        if (b.IsEmpty) return a;

        return FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.Right, b.Right), Math.Max(a.Bottom, b.Bottom));
    }

    public Rectangle Inflate(int dx, int dy) => new Rectangle(X - dx, Y - dy, Width + 2 * dx, Height + 2 * dy);
    public Rectangle Offset(int dx, int dy) => new Rectangle(X + dx, Y + dy, Width, Height);

    public static bool operator ==(Rectangle a, Rectangle b) => a.X == b.X && a.Y == b.Y && a.Width == b.Width && a.Height == b.Height;
    public static bool operator !=(Rectangle a, Rectangle b) => !(a == b);

    public bool Equals(Rectangle other) => this == other;
    public bool Equals(object? other) => other is Rectangle && Equals((Rectangle)other);
    public int GetHashCode() => ((X * 31 + Y) * 31 + Width) * 31 + Height;
    public string ToString() => "{X=" + X + ", Y=" + Y + ", Width=" + Width + ", Height=" + Height + "}";
}

public struct RectangleF : IStringable
{
    public float X, Y, Width, Height;

    public RectangleF(float x, float y, float width, float height) { X = x; Y = y; Width = width; Height = height; }

    public float Right => X + Width;
    public float Bottom => Y + Height;

    public string ToString() => "{X=" + X + ", Y=" + Y + ", Width=" + Width + ", Height=" + Height + "}";
}
