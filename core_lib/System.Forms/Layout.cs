/*
 *  System.Forms.dll
 *
 *  The values of the layout: Dock, Thickness, Orientation, TextAlign.
 */

using System;

public enum Dock : int
{
    None = 0,       // the control keeps its own bounds
    Top,
    Bottom,
    Left,
    Right,
    Fill,
}

// The edges of the parent that a control keeps its distance to when the parent is resized (Control.Anchor; it works for a control without a Dock). Left and
// Right together: the control grows with the parent; none of the two: it keeps its place in the middle (the same for Top and Bottom).
[Flags]
public enum Anchor : int
{
    None = 0,
    Left = 1,
    Top = 2,
    Right = 4,
    Bottom = 8,
}

// What a row or a column of a Grid takes: the size of its content (Auto), a number of pixels (Pixel), or a share of what is left (Star: the Value is the weight).
public enum GridUnit : int
{
    Auto = 0,
    Pixel,
    Star,
}

public struct GridLength : IStringable
{
    public GridUnit Unit;
    public int Value;

    public GridLength(GridUnit unit, int value) { Unit = unit; Value = value; }

    public static GridLength Auto => new GridLength(GridUnit.Auto, 0);
    public static GridLength Pixels(int pixels) => new GridLength(GridUnit.Pixel, pixels);
    public static GridLength Star(int weight) => new GridLength(GridUnit.Star, weight);

    // One length of a list: "auto", "100" (pixels), "*" (the weight 1) or "2*".
    public static bool TryParse(string text, out GridLength result)
    {
        result = Auto;
        text = text.Trim();

        if (string.Equals(text, "auto", StringComparison.OrdinalIgnoreCase))
            return true;

        int n;
        if (text.EndsWith("*"))
        {
            string w = text.Substring(0, text.Length - 1).Trim();
            if (w.Length == 0)
                n = 1;
            else if (!int.TryParse(w, out n) || n <= 0)
                return false;

            result = Star(n);
            return true;
        }

        if (!int.TryParse(text, out n) || n < 0)
            return false;

        result = Pixels(n);
        return true;
    }

    public string ToString()
    {
        if (Unit == GridUnit.Auto)
            return "auto";

        if (Unit == GridUnit.Pixel)
            return Value.ToString();

        return Value == 1 ? "*" : Value.ToString() + "*";
    }
}

public enum Orientation : int
{
    Horizontal = 0,
    Vertical,
}

public enum TextAlign : int
{
    Left = 0,
    Center,
    Right,
}

// The space around a control (Margin) or inside it (Padding), device pixels.
public struct Thickness
{
    public int Left, Top, Right, Bottom;

    public Thickness(int all) { Left = Top = Right = Bottom = all; }
    public Thickness(int horizontal, int vertical) { Left = Right = horizontal; Top = Bottom = vertical; }
    public Thickness(int left, int top, int right, int bottom) { Left = left; Top = top; Right = right; Bottom = bottom; }

    // A number is the same space on the four sides (padding: 8).
    public static implicit operator Thickness(int all) => new Thickness(all);

    public int Horizontal => Left + Right;
    public int Vertical => Top + Bottom;
}
