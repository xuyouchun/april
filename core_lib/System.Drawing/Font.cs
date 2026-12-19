/*
 *  System.Drawing.dll
 *
 *  Font: a font of the operating system (or the builtin one, family "builtin", used where no font is found). The size is in pixels.
 */

import System;

using System;
using System.Collections;
using System.Runtime;
using System.Runtime.InteropServices;


public class Font : IDisposable
{
    private long __handle;
    private String __family;
    private int __size;
    private Boolean __bold, __italic;
    private int __ascent, __descent, __lineGap, __space;

    public Font(String family, int pixels) : this(family, pixels, false, false) { }

    public Font(String family, int pixels, Boolean bold, Boolean italic)
    {
        if (pixels <= 0)
            throw new ArgumentException("the size of a font must be positive");

        NativeDrawing.Check();

        __family = family;
        __size = pixels;
        __bold = bold;
        __italic = italic;
        __handle = NativeDrawing.DrawingFontOpen(family, pixels, bold ? 700 : 400, italic ? 1 : 0);
        if (__handle == 0)
            throw new InvalidOperationException("the font can not be opened: " + family);

        NativeFontMetrics metrics;
        NativeDrawing.DrawingFontMetrics(__handle, out metrics);
        __ascent = metrics.Ascent;
        __descent = metrics.Descent;
        __lineGap = metrics.LineGap;
        __space = metrics.SpaceAdvance;
    }

    ~Font() { Dispose(); }

    public Void Dispose()
    {
        if (__handle != 0)
        {
            NativeDrawing.DrawingFontClose(__handle);
            __handle = 0;
        }
    }

    // The builtin font (a small bitmap font, the same on all platforms).
    public static Font Builtin(int pixels) => new Font("builtin", pixels);

    public String Family => __family;
    public int Size => __size;
    public Boolean Bold => __bold;
    public Boolean Italic => __italic;

    // Pixels above and below the baseline.
    public int Ascent => __ascent;
    public int Descent => __descent;
    public int Height => __ascent + __descent + __lineGap;
    public int SpaceWidth => __space;

    internal long Handle
    {
        get
        {
            if (__handle == 0)
                throw new ObjectDisposedException("Font");

            return __handle;
        }
    }

    private int[]? __ascii;

    // The advance of a character (the ones of ASCII are kept).
    public int GlyphWidth(uint codePoint)
    {
        if (codePoint < 128)
        {
            if (__ascii == null)
            {
                __ascii = new int[128];
                for (int i = 0; i < 128; i++)
                    __ascii[i] = -1;
            }

            int w = __ascii[(int)codePoint];
            if (w < 0)
            {
                w = NativeDrawing.DrawingGlyphAdvance(Handle, codePoint);
                __ascii[(int)codePoint] = w;
            }

            return w;
        }

        return NativeDrawing.DrawingGlyphAdvance(Handle, codePoint);
    }

    // The width of a part of a text of one line.
    public int MeasureWidth(String text, int start, int length)
    {
        int width = 0;
        int end = start + length;

        for (int i = start; i < end; i++)
        {
            Char c = text[i];
            if (Char.IsHighSurrogate(c) && i + 1 < end && Char.IsLowSurrogate(text[i + 1]))
            {
                width += GlyphWidth((uint)Char.ConvertToUtf32(c, text[i + 1]));
                i++;
            }
            else
            {
                width += GlyphWidth((uint)c);
            }
        }

        return width;
    }

    // The width of a text of one line.
    public int MeasureWidth(String text)
    {
        int count;
        uint[] points = NativeDrawing.CodePoints(text, out count);
        if (count == 0)
            return 0;

        return NativeDrawing.DrawingMeasure(Handle, Ptr.AddressOf(points), count);
    }

    // The names of the families of the system.
    public static String[] Families()
    {
        NativeDrawing.Check();

        void * buffer = NativeMemory.Alloc(65536 * 2);
        NativeDrawing.DrawingFontFamilies(buffer, 65536);
        List<String> list = new List<String>();

        // The names are 0 ended, the list ends with an empty name (two 0).
        int start = 0;
        for (int i = 0; i < 65536; i++)
        {
            if (Marshal.ReadInt16(buffer, i * 2) != 0)
                continue;

            if (i == start)
                break;

            list.Add(Marshal.PtrToStringUni(buffer + (long)(start * 2), i - start));
            start = i + 1;
        }

        NativeMemory.Free(buffer);
        return list.ToArray();
    }
}
