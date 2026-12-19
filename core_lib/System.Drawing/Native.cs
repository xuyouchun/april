/*
 *  System.Drawing.dll
 *
 *  NativeDrawing: the functions of april_drawing, the native part of the library. It is a resource of System.Drawing.apl (native/<platform>/), found by
 *  DllImport before the files (docs/ffi.md), written to the cache and loaded. The pixels are 32 bits, B G R A in memory, premultiplied by the alpha.
 */

import System;

using System;
using System.Runtime;
using System.Runtime.InteropServices;


// The font metrics of the native library (drawing_font_metrics_t).
[StructLayout(LayoutKind.Sequential)]
internal struct NativeFontMetrics
{
    public int Ascent, Descent, LineGap, SpaceAdvance, EmHeight;
}

internal static class NativeDrawing
{
    private const String Lib = "april_drawing";

    // The version of the interface that this code was written for (APRIL_DRAWING_ABI_VERSION).
    public const int AbiVersion = 1;

    [DllImport(Lib, EntryPoint = "drawing_abi_version")] private static extern int DrawingAbiVersion();

    [DllImport(Lib, EntryPoint = "drawing_fill_rect")] public static extern void DrawingFillRect(void * pixels, int stride, int x, int y, int width, int height, uint color);

    [DllImport(Lib, EntryPoint = "drawing_blit")] public static extern void DrawingBlit(void * dst, int dstStride, void * src, int srcStride, int width, int height, int mode, int opacity);

    [DllImport(Lib, EntryPoint = "drawing_blend_mask")] public static extern void DrawingBlendMask(void * dst, int dstStride, void * mask, int maskStride, int width, int height, uint color);

    [DllImport(Lib, EntryPoint = "drawing_draw_line")] public static extern void DrawingDrawLine(void * pixels, int stride, int clipX, int clipY, int clipWidth, int clipHeight,
                                                                 int x0, int y0, int x1, int y1, uint color, int aa);

    [DllImport(Lib, EntryPoint = "drawing_round_rect")] public static extern void DrawingRoundRect(void * pixels, int stride, int clipX, int clipY, int clipWidth, int clipHeight,
                                                                  Single x, Single y, Single width, Single height, Single radius, Single thickness, uint color);

    [DllImport(Lib, EntryPoint = "drawing_ellipse")] public static extern void DrawingEllipse(void * pixels, int stride, int clipX, int clipY, int clipWidth, int clipHeight,
                                                               Single x, Single y, Single width, Single height, Single thickness, uint color);

    [DllImport(Lib, EntryPoint = "drawing_fill_gradient")] public static extern void DrawingFillGradient(void * pixels, int stride, int x, int y, int width, int height, uint color0,
                                                                     uint color1, int vertical);

    [DllImport(Lib, EntryPoint = "drawing_scale")] public static extern void DrawingScale(void * dst, int dstWidth, int dstHeight, int dstStride, void * src, int srcWidth, int srcHeight,
                                                             int srcStride, int mode);

    [DllImport(Lib, CharSet = CharSet.Utf16, EntryPoint = "drawing_font_open")] public static extern long DrawingFontOpen(String? family, int pixels, int weight, int italic);

    [DllImport(Lib, EntryPoint = "drawing_font_close")] public static extern void DrawingFontClose(long font);

    [DllImport(Lib, EntryPoint = "drawing_font_metrics")] public static extern void DrawingFontMetrics(long font, out NativeFontMetrics metrics);

    [DllImport(Lib, EntryPoint = "drawing_glyph_advance")] public static extern int DrawingGlyphAdvance(long font, uint codePoint);

    [DllImport(Lib, EntryPoint = "drawing_measure")] public static extern int DrawingMeasure(long font, void * codePoints, int count);

    [DllImport(Lib, EntryPoint = "drawing_draw_text")] public static extern int DrawingDrawText(void * pixels, int stride, int clipX, int clipY, int clipWidth, int clipHeight,
                                                                  long font, void * codePoints, int count, int x, int y, uint color);

    [DllImport(Lib, EntryPoint = "drawing_font_families")] public static extern int DrawingFontFamilies(void * buffer, int capacity);

    private static Boolean __checked;

    // Compares the version of the native library with the one that this code is made for (at the first use).
    public static Void Check()
    {
        if (__checked)
            return;

        int version = DrawingAbiVersion();
        if (version != AbiVersion)
            throw new InvalidOperationException("the native part of System.Drawing has the version " + version + ", the library needs " + AbiVersion);

        __checked = true;
    }

    // The code points of a string (the surrogate pairs are one).
    public static uint[] CodePoints(String text, out int count)
    {
        uint[] result = new uint[text.Length];
        int n = 0;

        for (int i = 0; i < text.Length; i++)
        {
            Char c = text[i];
            if (Char.IsHighSurrogate(c) && i + 1 < text.Length && Char.IsLowSurrogate(text[i + 1]))
            {
                result[n++] = (uint)Char.ConvertToUtf32(c, text[i + 1]);
                i++;
            }
            else
            {
                result[n++] = (uint)c;
            }
        }

        count = n;
        return result;
    }
}
