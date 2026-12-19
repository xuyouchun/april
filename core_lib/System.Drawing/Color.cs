/*
 *  System.Drawing.dll
 *
 *  Color: a color of 4 channels of 8 bits (alpha, red, green, blue), not premultiplied. The bitmaps keep the premultiplied form (ToPremultiplied).
 */

import System;

using System;


public struct Color : IEquatable<Color>, IEquality, IStringable
{
    private UInt32 __argb;

    private Color(UInt32 argb) { __argb = argb; }

    public static Color FromArgb(Int32 alpha, Int32 red, Int32 green, Int32 blue)
    {
        if (alpha < 0 || alpha > 255 || red < 0 || red > 255 || green < 0 || green > 255 || blue < 0 || blue > 255)
            throw new ArgumentException("a channel of a color is 0 to 255");

        return new Color((UInt32)(((alpha << 24) | (red << 16) | (green << 8) | blue) & 0xFFFFFFFFL));
    }

    public static Color FromArgb(Int32 red, Int32 green, Int32 blue) => FromArgb(255, red, green, blue);

    // A color of the value 0xAARRGGBB.
    public static Color FromArgb(Int32 argb) => new Color((UInt32)((Int64)argb & 0xFFFFFFFFL));

    // The same color with another alpha.
    public static Color FromArgb(Int32 alpha, Color color) => FromArgb(alpha, color.R, color.G, color.B);

    // From a color of the form of the bitmaps (premultiplied).
    public static Color FromPremultiplied(UInt32 value)
    {
        UInt32 a = (UInt32)(value >> 24);
        if (a == 0 || a == 255)
            return new Color(value);

        Int64 av = a, v = value;
        Int64 r = Math.Min(255L, (((v >> 16) & 0xFF) * 255 + av / 2) / av);
        Int64 g = Math.Min(255L, (((v >> 8) & 0xFF) * 255 + av / 2) / av);
        Int64 b = Math.Min(255L, ((v & 0xFF) * 255 + av / 2) / av);

        return new Color((UInt32)((av << 24) | (r << 16) | (g << 8) | b));
    }

    public Int32 A => (Int32)((Int64)__argb >> 24);
    public Int32 R => (Int32)(((Int64)__argb >> 16) & 0xFF);
    public Int32 G => (Int32)(((Int64)__argb >> 8) & 0xFF);
    public Int32 B => (Int32)((Int64)__argb & 0xFF);

    public Int32 ToArgb() => (Int32)(Int64)__argb;

    // The channels multiplied by the alpha: the form of the pixels of a bitmap.
    public UInt32 ToPremultiplied()
    {
        Int64 argb = __argb, a = argb >> 24;
        if (a == 255)
            return __argb;

        Int64 r = (((argb >> 16) & 0xFF) * a + 127) / 255;
        Int64 g = (((argb >> 8) & 0xFF) * a + 127) / 255;
        Int64 b = ((argb & 0xFF) * a + 127) / 255;

        return (UInt32)((a << 24) | (r << 16) | (g << 8) | b);
    }

    public Boolean IsTransparent => A == 0;

    // The brightness of the color 0 to 1 (the luma of the channels).
    public Single GetBrightness() => (0.299f * R + 0.587f * G + 0.114f * B) / 255.0f;

    // A color between this and another (t = 0: this, 1: the other), in the channels that are not premultiplied.
    public Color Lerp(Color other, Single t)
    {
        if (t <= 0) return this;
        if (t >= 1) return other;

        return FromArgb((Int32)(A + (other.A - A) * t + 0.5f), (Int32)(R + (other.R - R) * t + 0.5f), (Int32)(G + (other.G - G) * t + 0.5f), (Int32)(B + (other.B - B) * t + 0.5f));
    }

    public Color Lighter(Single amount) => Lerp(FromArgb(A, 255, 255, 255), amount);
    public Color Darker(Single amount) => Lerp(FromArgb(A, 0, 0, 0), amount);

    public Boolean Equals(Color other) => __argb == other.__argb;
    public Boolean Equals(Object? other) => other is Color && Equals((Color)other);
    public Int32 GetHashCode() => ToArgb();

    public static Boolean operator ==(Color a, Color b) => a.__argb == b.__argb;
    public static Boolean operator !=(Color a, Color b) => a.__argb != b.__argb;

    public String ToString() => "Color [A=" + A + ", R=" + R + ", G=" + G + ", B=" + B + "]";

    public static Color Transparent => new Color(0x00FFFFFFu);
    public static Color Black => new Color(0xFF000000u);
    public static Color White => new Color(0xFFFFFFFFu);
    public static Color Red => new Color(0xFFFF0000u);
    public static Color Green => new Color(0xFF008000u);
    public static Color Lime => new Color(0xFF00FF00u);
    public static Color Blue => new Color(0xFF0000FFu);
    public static Color Yellow => new Color(0xFFFFFF00u);
    public static Color Cyan => new Color(0xFF00FFFFu);
    public static Color Magenta => new Color(0xFFFF00FFu);
    public static Color Gray => new Color(0xFF808080u);
    public static Color LightGray => new Color(0xFFD3D3D3u);
    public static Color DarkGray => new Color(0xFFA9A9A9u);
    public static Color Silver => new Color(0xFFC0C0C0u);
    public static Color Orange => new Color(0xFFFFA500u);
    public static Color Purple => new Color(0xFF800080u);
    public static Color Brown => new Color(0xFFA52A2Au);
    public static Color Pink => new Color(0xFFFFC0CBu);
    public static Color Navy => new Color(0xFF000080u);
    public static Color Teal => new Color(0xFF008080u);
    public static Color Olive => new Color(0xFF808000u);
    public static Color Maroon => new Color(0xFF800000u);
    public static Color CornflowerBlue => new Color(0xFF6495EDu);
    public static Color DodgerBlue => new Color(0xFF1E90FFu);
    public static Color Gold => new Color(0xFFFFD700u);
    public static Color Crimson => new Color(0xFFDC143Cu);
}
