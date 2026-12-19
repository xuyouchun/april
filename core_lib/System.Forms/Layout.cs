/*
 *  System.Forms.dll
 *
 *  The values of the layout: Dock, Thickness, Orientation, TextAlign.
 */

import System;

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

    public int Horizontal => Left + Right;
    public int Vertical => Top + Bottom;
}
