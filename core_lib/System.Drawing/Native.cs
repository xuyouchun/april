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
    public Int32 Ascent, Descent, LineGap, SpaceAdvance, EmHeight;
}

internal static class NativeDrawing
{
    private const String Lib = "april_drawing";

    // The version of the interface that this code was written for (APRIL_DRAWING_ABI_VERSION).
    public const Int32 AbiVersion = 1;

    [DllImport(Lib)] private static extern Int32 drawing_abi_version();

    [DllImport(Lib)] public static extern void drawing_fill_rect(Ptr pixels, Int32 stride, Int32 x, Int32 y, Int32 width, Int32 height, UInt32 color);

    [DllImport(Lib)] public static extern void drawing_blit(Ptr dst, Int32 dstStride, Ptr src, Int32 srcStride, Int32 width, Int32 height, Int32 mode, Int32 opacity);

    [DllImport(Lib)] public static extern void drawing_blend_mask(Ptr dst, Int32 dstStride, Ptr mask, Int32 maskStride, Int32 width, Int32 height, UInt32 color);

    [DllImport(Lib)] public static extern void drawing_draw_line(Ptr pixels, Int32 stride, Int32 clipX, Int32 clipY, Int32 clipWidth, Int32 clipHeight,
                                                                 Int32 x0, Int32 y0, Int32 x1, Int32 y1, UInt32 color, Int32 aa);

    [DllImport(Lib)] public static extern void drawing_round_rect(Ptr pixels, Int32 stride, Int32 clipX, Int32 clipY, Int32 clipWidth, Int32 clipHeight,
                                                                  Single x, Single y, Single width, Single height, Single radius, Single thickness, UInt32 color);

    [DllImport(Lib)] public static extern void drawing_ellipse(Ptr pixels, Int32 stride, Int32 clipX, Int32 clipY, Int32 clipWidth, Int32 clipHeight,
                                                               Single x, Single y, Single width, Single height, Single thickness, UInt32 color);

    [DllImport(Lib)] public static extern void drawing_fill_gradient(Ptr pixels, Int32 stride, Int32 x, Int32 y, Int32 width, Int32 height, UInt32 color0,
                                                                     UInt32 color1, Int32 vertical);

    [DllImport(Lib)] public static extern void drawing_scale(Ptr dst, Int32 dstWidth, Int32 dstHeight, Int32 dstStride, Ptr src, Int32 srcWidth, Int32 srcHeight,
                                                             Int32 srcStride, Int32 mode);

    [DllImport(Lib, CharSet = CharSet.Utf16)] public static extern Int64 drawing_font_open(String? family, Int32 pixels, Int32 weight, Int32 italic);

    [DllImport(Lib)] public static extern void drawing_font_close(Int64 font);

    [DllImport(Lib)] public static extern void drawing_font_metrics(Int64 font, out NativeFontMetrics metrics);

    [DllImport(Lib)] public static extern Int32 drawing_glyph_advance(Int64 font, UInt32 codePoint);

    [DllImport(Lib)] public static extern Int32 drawing_measure(Int64 font, Ptr codePoints, Int32 count);

    [DllImport(Lib)] public static extern Int32 drawing_draw_text(Ptr pixels, Int32 stride, Int32 clipX, Int32 clipY, Int32 clipWidth, Int32 clipHeight,
                                                                  Int64 font, Ptr codePoints, Int32 count, Int32 x, Int32 y, UInt32 color);

    [DllImport(Lib)] public static extern Int32 drawing_font_families(Ptr buffer, Int32 capacity);

    private static Boolean __checked;

    // Compares the version of the native library with the one that this code is made for (at the first use).
    public static Void Check()
    {
        if (__checked)
            return;

        Int32 version = drawing_abi_version();
        if (version != AbiVersion)
            throw new InvalidOperationException("the native part of System.Drawing has the version " + version + ", the library needs " + AbiVersion);

        __checked = true;
    }

    // The code points of a string (the surrogate pairs are one).
    public static UInt32[] CodePoints(String text, out Int32 count)
    {
        UInt32[] result = new UInt32[text.Length];
        Int32 n = 0;

        for (Int32 i = 0; i < text.Length; i++)
        {
            Char c = text[i];
            if (Char.IsHighSurrogate(c) && i + 1 < text.Length && Char.IsLowSurrogate(text[i + 1]))
            {
                result[n++] = (UInt32)Char.ConvertToUtf32(c, text[i + 1]);
                i++;
            }
            else
            {
                result[n++] = (UInt32)c;
            }
        }

        count = n;
        return result;
    }
}
