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
    private int __width, __height;

    public Bitmap(int width, int height)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentException("the size of a bitmap must be positive");

        NativeDrawing.Check();

        __width = width;
        __height = height;
        __pixels = NativeMemory.Alloc((long)width * height * 4);
        NativeMemory.Fill(__pixels, 0, (long)width * height * 4);
    }

    ~Bitmap() { Dispose(); }

    public int Width => __width;
    public int Height => __height;
    public Size Size => new Size(__width, __height);

    // The bytes of a row.
    public int Stride => __width * 4;

    // The row length in pixels (the stride that the native functions take).
    public int PixelStride => __width;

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

    public void Dispose()
    {
        if (!__pixels.IsNull)
        {
            NativeMemory.Free(__pixels);
            __pixels = Ptr.Null;
        }
    }

    // Fills all pixels (also the alpha) with the color.
    public void Clear(Color color)
    {
        int n = __width * __height;
        uint v = color.ToPremultiplied();

        NativeDrawing.DrawingFillRect(Pixels, PixelStride, 0, 0, __width, __height, v);
    }

    public Color GetPixel(int x, int y)
    {
        CheckRange(x, y);
        return Color.FromPremultiplied(GetRaw(x, y));
    }

    public void SetPixel(int x, int y, Color color)
    {
        CheckRange(x, y);
        SetRaw(x, y, color.ToPremultiplied());
    }

    // The premultiplied value of a pixel.
    public uint GetRaw(int x, int y) => ((Ptr<uint>)Pixels)[y * __width + x];

    public void SetRaw(int x, int y, uint value)
    {
        ((Ptr<uint>)Pixels)[y * __width + x] = value;
    }

    private void CheckRange(int x, int y)
    {
        if (x < 0 || y < 0 || x >= __width || y >= __height)
            throw new ArgumentException("the pixel is out of the bitmap");
    }

    // A hash of all pixels (FNV-1a), for the tests.
    public uint Checksum()
    {
        Ptr<uint> p = (Ptr<uint>)Pixels;
        uint h = 2166136261u;
        int n = __width * __height;

        for (int i = 0; i < n; i++)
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
        Ptr<uint> src = (Ptr<uint>)Pixels, dst = (Ptr<uint>)result.Pixels;

        for (int y = 0; y < r.Height; y++)
            for (int x = 0; x < r.Width; x++)
                dst[y * r.Width + x] = src[(r.Y + y) * __width + r.X + x];

        return result;
    }

    // A scaled copy (smooth = bilinear).
    public Bitmap Scale(int width, int height, bool smooth)
    {
        Bitmap result = new Bitmap(width, height);
        NativeDrawing.DrawingScale(result.Pixels, width, height, width, Pixels, __width, __height, __width, smooth ? 1 : 0);
        return result;
    }

    // The pixels as 0xAARRGGBB, not premultiplied.
    public uint[] ToArgbArray()
    {
        uint[] result = new uint[__width * __height];
        Ptr<uint> p = (Ptr<uint>)Pixels;

        for (int i = 0; i < result.Length; i++)
            result[i] = (uint)Color.FromPremultiplied(p[i]).ToArgb();

        return result;
    }
}
