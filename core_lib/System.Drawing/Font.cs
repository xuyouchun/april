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
    private Int64 __handle;
    private String __family;
    private Int32 __size;
    private Boolean __bold, __italic;
    private Int32 __ascent, __descent, __lineGap, __space;

    public Font(String family, Int32 pixels) : this(family, pixels, false, false) { }

    public Font(String family, Int32 pixels, Boolean bold, Boolean italic)
    {
        if (pixels <= 0)
            throw new ArgumentException("the size of a font must be positive");

        NativeDrawing.Check();

        __family = family;
        __size = pixels;
        __bold = bold;
        __italic = italic;
        __handle = NativeDrawing.drawing_font_open(family, pixels, bold ? 700 : 400, italic ? 1 : 0);
        if (__handle == 0)
            throw new InvalidOperationException("the font can not be opened: " + family);

        Ptr buffer = NativeMemory.Alloc(20);
        NativeDrawing.drawing_font_metrics(__handle, buffer);
        __ascent = Marshal.ReadInt32(buffer, 0);
        __descent = Marshal.ReadInt32(buffer, 4);
        __lineGap = Marshal.ReadInt32(buffer, 8);
        __space = Marshal.ReadInt32(buffer, 12);
        NativeMemory.Free(buffer);
    }

    ~Font() { Dispose(); }

    public Void Dispose()
    {
        if (__handle != 0)
        {
            NativeDrawing.drawing_font_close(__handle);
            __handle = 0;
        }
    }

    // The builtin font (a small bitmap font, the same on all platforms).
    public static Font Builtin(Int32 pixels) => new Font("builtin", pixels);

    public String Family => __family;
    public Int32 Size => __size;
    public Boolean Bold => __bold;
    public Boolean Italic => __italic;

    // Pixels above and below the baseline.
    public Int32 Ascent => __ascent;
    public Int32 Descent => __descent;
    public Int32 Height => __ascent + __descent + __lineGap;
    public Int32 SpaceWidth => __space;

    internal Int64 Handle
    {
        get
        {
            if (__handle == 0)
                throw new ObjectDisposedException("Font");

            return __handle;
        }
    }

    private Int32[]? __ascii;

    // The advance of a character (the ones of ASCII are kept).
    public Int32 GlyphWidth(UInt32 codePoint)
    {
        if (codePoint < 128)
        {
            if (__ascii == null)
            {
                __ascii = new Int32[128];
                for (Int32 i = 0; i < 128; i++)
                    __ascii[i] = -1;
            }

            Int32 w = __ascii[(Int32)codePoint];
            if (w < 0)
            {
                w = NativeDrawing.drawing_glyph_advance(Handle, codePoint);
                __ascii[(Int32)codePoint] = w;
            }

            return w;
        }

        return NativeDrawing.drawing_glyph_advance(Handle, codePoint);
    }

    // The width of a part of a text of one line.
    public Int32 MeasureWidth(String text, Int32 start, Int32 length)
    {
        Int32 width = 0;
        Int32 end = start + length;

        for (Int32 i = start; i < end; i++)
        {
            Char c = text[i];
            if (Char.IsHighSurrogate(c) && i + 1 < end && Char.IsLowSurrogate(text[i + 1]))
            {
                width += GlyphWidth((UInt32)Char.ConvertToUtf32(c, text[i + 1]));
                i++;
            }
            else
            {
                width += GlyphWidth((UInt32)c);
            }
        }

        return width;
    }

    // The width of a text of one line.
    public Int32 MeasureWidth(String text)
    {
        Int32 count;
        UInt32[] points = NativeDrawing.CodePoints(text, out count);
        if (count == 0)
            return 0;

        return NativeDrawing.drawing_measure(Handle, Ptr.AddressOf(points), count);
    }

    // The names of the families of the system.
    public static String[] Families()
    {
        NativeDrawing.Check();

        Ptr buffer = NativeMemory.Alloc(65536 * 2);
        NativeDrawing.drawing_font_families(buffer, 65536);
        List<String> list = new List<String>();
        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        for (Int32 i = 0; i < 65536; i++)
        {
            Char c = (Char)Marshal.ReadInt16(buffer, i * 2);
            if (c == (Char)0)
            {
                if (sb.Length == 0)
                    break;                  // two 0: the end

                list.Add(sb.ToString());
                sb.Clear();
            }
            else
            {
                sb.Append(c);
            }
        }

        NativeMemory.Free(buffer);
        return list.ToArray();
    }
}
