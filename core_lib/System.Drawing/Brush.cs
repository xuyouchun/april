/*
 *  System.Drawing.dll
 *
 *  Brush and Pen.
 */

import System;

using System;


public abstract class Brush
{
}

public class SolidBrush : Brush
{
    public Color Color;

    public SolidBrush(Color color) { Color = color; }
}

// A gradient between two colors, along the vertical or horizontal axis of the area where it is used.
public class LinearGradientBrush : Brush
{
    public Color Color0, Color1;
    public Boolean Vertical;

    public LinearGradientBrush(Color color0, Color color1, Boolean vertical)
    {
        Color0 = color0;
        Color1 = color1;
        Vertical = vertical;
    }
}

public class Pen
{
    public Color Color;
    public Single Width;

    public Pen(Color color) { Color = color; Width = 1; }
    public Pen(Color color, Single width) { Color = color; Width = width; }
}
