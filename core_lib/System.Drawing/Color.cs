/*
 *  System.Drawing.dll
 *
 *  Color: a color of 4 channels of 8 bits (alpha, red, green, blue), not premultiplied. The bitmaps keep the premultiplied form (ToPremultiplied).
 */

import System;

using System;


public struct Color : IEquatable<Color>, IEquality, IStringable
{
    private uint __argb;

    private Color(uint argb) { __argb = argb; }

    public static Color FromArgb(int alpha, int red, int green, int blue)
    {
        if (alpha < 0 || alpha > 255 || red < 0 || red > 255 || green < 0 || green > 255 || blue < 0 || blue > 255)
            throw new ArgumentException("a channel of a color is 0 to 255");

        return new Color((uint)(((alpha << 24) | (red << 16) | (green << 8) | blue) & 0xFFFFFFFFL));
    }

    public static Color FromArgb(int red, int green, int blue) => FromArgb(255, red, green, blue);

    // A color of the value 0xAARRGGBB.
    public static Color FromArgb(int argb) => new Color((uint)((long)argb & 0xFFFFFFFFL));

    // The same color with another alpha.
    public static Color FromArgb(int alpha, Color color) => FromArgb(alpha, color.R, color.G, color.B);

    // From a color of the form of the bitmaps (premultiplied).
    public static Color FromPremultiplied(uint value)
    {
        uint a = (uint)(value >> 24);
        if (a == 0 || a == 255)
            return new Color(value);

        long av = a, v = value;
        long r = Math.Min(255L, (((v >> 16) & 0xFF) * 255 + av / 2) / av);
        long g = Math.Min(255L, (((v >> 8) & 0xFF) * 255 + av / 2) / av);
        long b = Math.Min(255L, ((v & 0xFF) * 255 + av / 2) / av);

        return new Color((uint)((av << 24) | (r << 16) | (g << 8) | b));
    }

    public int A => (int)((long)__argb >> 24);
    public int R => (int)(((long)__argb >> 16) & 0xFF);
    public int G => (int)(((long)__argb >> 8) & 0xFF);
    public int B => (int)((long)__argb & 0xFF);

    public int ToArgb() => (int)(long)__argb;

    // The channels multiplied by the alpha: the form of the pixels of a bitmap.
    public uint ToPremultiplied()
    {
        long argb = __argb, a = argb >> 24;
        if (a == 255)
            return __argb;

        long r = (((argb >> 16) & 0xFF) * a + 127) / 255;
        long g = (((argb >> 8) & 0xFF) * a + 127) / 255;
        long b = ((argb & 0xFF) * a + 127) / 255;

        return (uint)((a << 24) | (r << 16) | (g << 8) | b);
    }

    public bool IsTransparent => A == 0;

    // The brightness of the color 0 to 1 (the luma of the channels).
    public float GetBrightness() => (0.299f * R + 0.587f * G + 0.114f * B) / 255.0f;

    // A color between this and another (t = 0: this, 1: the other), in the channels that are not premultiplied.
    public Color Lerp(Color other, float t)
    {
        if (t <= 0) return this;
        if (t >= 1) return other;

        return FromArgb((int)(A + (other.A - A) * t + 0.5f), (int)(R + (other.R - R) * t + 0.5f), (int)(G + (other.G - G) * t + 0.5f), (int)(B + (other.B - B) * t + 0.5f));
    }

    public Color Lighter(float amount) => Lerp(FromArgb(A, 255, 255, 255), amount);
    public Color Darker(float amount) => Lerp(FromArgb(A, 0, 0, 0), amount);

    public bool Equals(Color other) => __argb == other.__argb;
    public bool Equals(object? other) => other is Color && Equals((Color)other);
    public int GetHashCode() => ToArgb();

    public static bool operator ==(Color a, Color b) => a.__argb == b.__argb;
    public static bool operator !=(Color a, Color b) => a.__argb != b.__argb;

    public string ToString() => "Color [A=" + A + ", R=" + R + ", G=" + G + ", B=" + B + "]";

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
