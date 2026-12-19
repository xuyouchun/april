/*
 *  System.Drawing.dll
 *
 *  Bitmap: a rectangle of pixels in native memory. A pixel is 32 bits (B G R A in the memory), premultiplied by the alpha (see Color).
 */

import System;

using System;
using System.Collections;
using System.Runtime;
using System.Runtime.InteropServices;


public class Bitmap : IDisposable
{
    private Ptr __pixels;
    private Int32 __width, __height;

    public Bitmap(Int32 width, Int32 height)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentException("the size of a bitmap must be positive");

        NativeDrawing.Check();

        __width = width;
        __height = height;
        __pixels = NativeMemory.Alloc((Int64)width * height * 4);
        NativeMemory.Fill(__pixels, 0, (Int64)width * height * 4);
    }

    ~Bitmap() { Dispose(); }

    public Int32 Width => __width;
    public Int32 Height => __height;
    public Size Size => new Size(__width, __height);

    // The bytes of a row.
    public Int32 Stride => __width * 4;

    // The row length in pixels (the stride that the native functions take).
    public Int32 PixelStride => __width;

    // The memory of the pixels (for the native functions; valid until Dispose).
    public Ptr Pixels
    {
        get
        {
            if (__pixels.IsNull)
                throw new ObjectDisposedException("Bitmap");

            return __pixels;
        }
    }

    public Void Dispose()
    {
        if (!__pixels.IsNull)
        {
            NativeMemory.Free(__pixels);
            __pixels = Ptr.Null;
        }
    }

    // Fills all pixels (also the alpha) with the color.
    public Void Clear(Color color)
    {
        Int32 n = __width * __height;
        UInt32 v = color.ToPremultiplied();

        NativeDrawing.drawing_fill_rect(Pixels, PixelStride, 0, 0, __width, __height, v);
    }

    public Color GetPixel(Int32 x, Int32 y)
    {
        CheckRange(x, y);
        return Color.FromPremultiplied(GetRaw(x, y));
    }

    public Void SetPixel(Int32 x, Int32 y, Color color)
    {
        CheckRange(x, y);
        SetRaw(x, y, color.ToPremultiplied());
    }

    // The premultiplied value of a pixel.
    public UInt32 GetRaw(Int32 x, Int32 y) => ((Ptr<UInt32>)Pixels)[y * __width + x];

    public Void SetRaw(Int32 x, Int32 y, UInt32 value)
    {
        ((Ptr<UInt32>)Pixels)[y * __width + x] = value;
    }

    private Void CheckRange(Int32 x, Int32 y)
    {
        if (x < 0 || y < 0 || x >= __width || y >= __height)
            throw new ArgumentException("the pixel is out of the bitmap");
    }

    // A hash of all pixels (FNV-1a), for the tests.
    public UInt32 Checksum()
    {
        Ptr<UInt32> p = (Ptr<UInt32>)Pixels;
        UInt32 h = 2166136261u;
        Int32 n = __width * __height;

        for (Int32 i = 0; i < n; i++)
        {
            h ^= p[i];
            h *= 16777619u;
        }

        return h;
    }

    public Graphics CreateGraphics() => new Graphics(this);

    // A copy of a part.
    public Bitmap Crop(Rectangle area)
    {
        Rectangle r = Rectangle.Intersect(area, new Rectangle(0, 0, __width, __height));
        if (r.IsEmpty)
            throw new ArgumentException("the area is out of the bitmap");

        Bitmap result = new Bitmap(r.Width, r.Height);
        Ptr<UInt32> src = (Ptr<UInt32>)Pixels, dst = (Ptr<UInt32>)result.Pixels;

        for (Int32 y = 0; y < r.Height; y++)
            for (Int32 x = 0; x < r.Width; x++)
                dst[y * r.Width + x] = src[(r.Y + y) * __width + r.X + x];

        return result;
    }

    // A scaled copy (smooth = bilinear).
    public Bitmap Scale(Int32 width, Int32 height, Boolean smooth)
    {
        Bitmap result = new Bitmap(width, height);
        NativeDrawing.drawing_scale(result.Pixels, width, height, width, Pixels, __width, __height, __width, smooth ? 1 : 0);
        return result;
    }

    // The pixels as 0xAARRGGBB, not premultiplied.
    public UInt32[] ToArgbArray()
    {
        UInt32[] result = new UInt32[__width * __height];
        Ptr<UInt32> p = (Ptr<UInt32>)Pixels;

        for (Int32 i = 0; i < result.Length; i++)
            result[i] = (UInt32)Color.FromPremultiplied(p[i]).ToArgb();

        return result;
    }
}
