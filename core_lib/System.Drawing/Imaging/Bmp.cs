/*
 *  System.Drawing.dll
 *
 *  Bmp: reads and writes BMP images: 24 and 32 bits without compression (reading also the bitfield header of 32 bits, bottom-up and top-down rows).
 *  Writing: 32 bits with an alpha (BITMAPINFOHEADER, bottom-up).
 */

import System;

using System;
using System.IO;

namespace Imaging;

public static class Bmp
{
    public static UInt8[] Encode(Bitmap bitmap)
    {
        Int32 w = bitmap.Width, h = bitmap.Height;
        Int32 size = w * h * 4;
        UInt8[] data = new UInt8[54 + size];

        data[0] = (UInt8)'B';
        data[1] = (UInt8)'M';
        WriteInt(data, 2, 54 + size);
        WriteInt(data, 10, 54);
        WriteInt(data, 14, 40);
        WriteInt(data, 18, w);
        WriteInt(data, 22, h);
        data[26] = 1;           // planes
        data[28] = 32;          // bits
        WriteInt(data, 34, size);

        UInt32[] argb = bitmap.ToArgbArray();
        Int32 pos = 54;

        for (Int32 y = h - 1; y >= 0; y--)
        {
            for (Int32 x = 0; x < w; x++)
            {
                Int64 v = argb[y * w + x];
                data[pos++] = (UInt8)(v & 0xFF);
                data[pos++] = (UInt8)((v >> 8) & 0xFF);
                data[pos++] = (UInt8)((v >> 16) & 0xFF);
                data[pos++] = (UInt8)((v >> 24) & 0xFF);
            }
        }

        return data;
    }

    public static Void Save(Bitmap bitmap, String path)
    {
        File.WriteAllBytes(path, Encode(bitmap));
    }

    public static Bitmap Load(String path) => Decode(File.ReadAllBytes(path));

    public static Bitmap Decode(UInt8[] data)
    {
        if (data.Length < 54 || data[0] != (UInt8)'B' || data[1] != (UInt8)'M')
            throw new FormatException("not a BMP image");

        Int32 offset = ReadInt(data, 10);
        Int32 headerSize = ReadInt(data, 14);
        Int32 width = ReadInt(data, 18);
        Int32 height = ReadInt(data, 22);
        Int32 bits = data[28] | (data[29] << 8);
        Int32 compression = ReadInt(data, 30);

        if (headerSize < 40)
            throw new NotSupportedException("old BMP headers are not supported");

        if (compression != 0 && compression != 3)
            throw new NotSupportedException("compressed BMP images are not supported");

        if (bits != 24 && bits != 32)
            throw new NotSupportedException("BMP images of " + bits + " bits are not supported");

        Boolean topDown = height < 0;
        if (topDown)
            height = -height;

        if (width <= 0 || height <= 0)
            throw new FormatException("the BMP image has no size");

        Int32 bytes = bits / 8;
        Int32 stride = (width * bytes + 3) / 4 * 4;

        if (offset + stride * (height - 1) + width * bytes > data.Length)
            throw new FormatException("the BMP image is cut");

        Boolean hasAlpha = false;
        if (bits == 32)
        {
            for (Int32 y = 0; y < height && !hasAlpha; y++)
                for (Int32 x = 0; x < width; x++)
                    if (data[offset + y * stride + x * 4 + 3] != 0) { hasAlpha = true; break; }
        }

        Bitmap bitmap = new Bitmap(width, height);

        for (Int32 y = 0; y < height; y++)
        {
            Int32 row = offset + (topDown ? y : height - 1 - y) * stride;

            for (Int32 x = 0; x < width; x++)
            {
                Int32 o = row + x * bytes;
                Int32 a = (bits == 32 && hasAlpha) ? data[o + 3] : 255;

                bitmap.SetRaw(x, y, Color.FromArgb(a, data[o + 2], data[o + 1], data[o]).ToPremultiplied());
            }
        }

        return bitmap;
    }

    private static Int32 ReadInt(UInt8[] data, Int32 pos) => data[pos] | (data[pos + 1] << 8) | (data[pos + 2] << 16) | (data[pos + 3] << 24);

    private static Void WriteInt(UInt8[] data, Int32 pos, Int32 value)
    {
        data[pos] = (UInt8)value;
        data[pos + 1] = (UInt8)(value >> 8);
        data[pos + 2] = (UInt8)(value >> 16);
        data[pos + 3] = (UInt8)(value >> 24);
    }
}
