/*
 *  System.Drawing.dll
 *
 *  Point, Size, Rectangle and their Single forms.
 */

import System;

using System;


public struct Point : IEquatable<Point>, IStringable
{
    public Int32 X, Y;

    public Point(Int32 x, Int32 y) { X = x; Y = y; }

    public static Point Empty => new Point(0, 0);

    public Point Offset(Int32 dx, Int32 dy) => new Point(X + dx, Y + dy);

    public static Point operator +(Point p, Size s) => new Point(p.X + s.Width, p.Y + s.Height);
    public static Point operator -(Point p, Size s) => new Point(p.X - s.Width, p.Y - s.Height);
    public static Boolean operator ==(Point a, Point b) => a.X == b.X && a.Y == b.Y;
    public static Boolean operator !=(Point a, Point b) => a.X != b.X || a.Y != b.Y;

    public Boolean Equals(Point other) => X == other.X && Y == other.Y;
    public Boolean Equals(Object? other) => other is Point && Equals((Point)other);
    public Int32 GetHashCode() => X * 397 ^ Y;
    public String ToString() => "{X=" + X + ", Y=" + Y + "}";
}

public struct PointF : IStringable
{
    public Single X, Y;

    public PointF(Single x, Single y) { X = x; Y = y; }

    public String ToString() => "{X=" + X + ", Y=" + Y + "}";
}

public struct Size : IEquatable<Size>, IStringable
{
    public Int32 Width, Height;

    public Size(Int32 width, Int32 height) { Width = width; Height = height; }

    public static Size Empty => new Size(0, 0);
    public Boolean IsEmpty => Width == 0 && Height == 0;

    public static Boolean operator ==(Size a, Size b) => a.Width == b.Width && a.Height == b.Height;
    public static Boolean operator !=(Size a, Size b) => a.Width != b.Width || a.Height != b.Height;

    public Boolean Equals(Size other) => Width == other.Width && Height == other.Height;
    public Boolean Equals(Object? other) => other is Size && Equals((Size)other);
    public Int32 GetHashCode() => Width * 397 ^ Height;
    public String ToString() => "{Width=" + Width + ", Height=" + Height + "}";
}

public struct SizeF : IStringable
{
    public Single Width, Height;

    public SizeF(Single width, Single height) { Width = width; Height = height; }

    public String ToString() => "{Width=" + Width + ", Height=" + Height + "}";
}

public struct Rectangle : IEquatable<Rectangle>, IStringable
{
    public Int32 X, Y, Width, Height;

    public Rectangle(Int32 x, Int32 y, Int32 width, Int32 height) { X = x; Y = y; Width = width; Height = height; }
    public Rectangle(Point location, Size size) { X = location.X; Y = location.Y; Width = size.Width; Height = size.Height; }

    public static Rectangle Empty => new Rectangle(0, 0, 0, 0);

    public static Rectangle FromLTRB(Int32 left, Int32 top, Int32 right, Int32 bottom) => new Rectangle(left, top, right - left, bottom - top);

    public Int32 Left => X;
    public Int32 Top => Y;
    public Int32 Right => X + Width;
    public Int32 Bottom => Y + Height;
    public Point Location => new Point(X, Y);
    public Size Size => new Size(Width, Height);
    public Boolean IsEmpty => Width <= 0 || Height <= 0;

    public Boolean Contains(Int32 x, Int32 y) => x >= X && y >= Y && x < X + Width && y < Y + Height;
    public Boolean Contains(Point p) => Contains(p.X, p.Y);
    public Boolean Contains(Rectangle r) => r.X >= X && r.Y >= Y && r.Right <= Right && r.Bottom <= Bottom;

    public Boolean IntersectsWith(Rectangle r) => r.X < Right && X < r.Right && r.Y < Bottom && Y < r.Bottom;

    // The common part (an empty rectangle if there is none).
    public static Rectangle Intersect(Rectangle a, Rectangle b)
    {
        Int32 x1 = Math.Max(a.X, b.X), y1 = Math.Max(a.Y, b.Y);
        Int32 x2 = Math.Min(a.Right, b.Right), y2 = Math.Min(a.Bottom, b.Bottom);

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

    public Rectangle Inflate(Int32 dx, Int32 dy) => new Rectangle(X - dx, Y - dy, Width + 2 * dx, Height + 2 * dy);
    public Rectangle Offset(Int32 dx, Int32 dy) => new Rectangle(X + dx, Y + dy, Width, Height);

    public static Boolean operator ==(Rectangle a, Rectangle b) => a.X == b.X && a.Y == b.Y && a.Width == b.Width && a.Height == b.Height;
    public static Boolean operator !=(Rectangle a, Rectangle b) => !(a == b);

    public Boolean Equals(Rectangle other) => this == other;
    public Boolean Equals(Object? other) => other is Rectangle && Equals((Rectangle)other);
    public Int32 GetHashCode() => ((X * 31 + Y) * 31 + Width) * 31 + Height;
    public String ToString() => "{X=" + X + ", Y=" + Y + ", Width=" + Width + ", Height=" + Height + "}";
}

public struct RectangleF : IStringable
{
    public Single X, Y, Width, Height;

    public RectangleF(Single x, Single y, Single width, Single height) { X = x; Y = y; Width = width; Height = height; }

    public Single Right => X + Width;
    public Single Bottom => Y + Height;

    public String ToString() => "{X=" + X + ", Y=" + Y + ", Width=" + Width + ", Height=" + Height + "}";
}
