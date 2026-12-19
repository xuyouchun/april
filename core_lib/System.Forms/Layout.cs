/*
 *  System.Forms.dll
 *
 *  The values of the layout: Dock, Thickness, Orientation, TextAlign.
 */

import System;

using System;

public enum Dock : Int32
{
    None = 0,       // the control keeps its own bounds
    Top,
    Bottom,
    Left,
    Right,
    Fill,
}

public enum Orientation : Int32
{
    Horizontal = 0,
    Vertical,
}

public enum TextAlign : Int32
{
    Left = 0,
    Center,
    Right,
}

// The space around a control (Margin) or inside it (Padding), device pixels.
public struct Thickness
{
    public Int32 Left, Top, Right, Bottom;

    public Thickness(Int32 all) { Left = Top = Right = Bottom = all; }
    public Thickness(Int32 horizontal, Int32 vertical) { Left = Right = horizontal; Top = Bottom = vertical; }
    public Thickness(Int32 left, Int32 top, Int32 right, Int32 bottom) { Left = left; Top = top; Right = right; Bottom = bottom; }

    public Int32 Horizontal => Left + Right;
    public Int32 Vertical => Top + Bottom;
}
