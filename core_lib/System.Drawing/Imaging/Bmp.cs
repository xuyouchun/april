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
    public static byte[] Encode(Bitmap bitmap)
    {
        int w = bitmap.Width, h = bitmap.Height;
        int size = w * h * 4;
        byte[] data = new byte[54 + size];

        data[0] = (byte)'B';
        data[1] = (byte)'M';
        WriteInt(data, 2, 54 + size);
        WriteInt(data, 10, 54);
        WriteInt(data, 14, 40);
        WriteInt(data, 18, w);
        WriteInt(data, 22, h);
        data[26] = 1;           // planes
        data[28] = 32;          // bits
        WriteInt(data, 34, size);

        uint[] argb = bitmap.ToArgbArray();
        int pos = 54;

        for (int y = h - 1; y >= 0; y--)
        {
            for (int x = 0; x < w; x++)
            {
                long v = argb[y * w + x];
                data[pos++] = (byte)(v & 0xFF);
                data[pos++] = (byte)((v >> 8) & 0xFF);
                data[pos++] = (byte)((v >> 16) & 0xFF);
                data[pos++] = (byte)((v >> 24) & 0xFF);
            }
        }

        return data;
    }

    public static void Save(Bitmap bitmap, string path)
    {
        File.WriteAllBytes(path, Encode(bitmap));
    }

    public static Bitmap Load(string path) => Decode(File.ReadAllBytes(path));

    public static Bitmap Decode(byte[] data)
    {
        if (data.Length < 54 || data[0] != (byte)'B' || data[1] != (byte)'M')
            throw new FormatException("not a BMP image");

        int offset = ReadInt(data, 10);
        int headerSize = ReadInt(data, 14);
        int width = ReadInt(data, 18);
        int height = ReadInt(data, 22);
        int bits = data[28] | (data[29] << 8);
        int compression = ReadInt(data, 30);

        if (headerSize < 40)
            throw new NotSupportedException("old BMP headers are not supported");

        if (compression != 0 && compression != 3)
            throw new NotSupportedException("compressed BMP images are not supported");

        if (bits != 24 && bits != 32)
            throw new NotSupportedException("BMP images of " + bits + " bits are not supported");

        bool topDown = height < 0;
        if (topDown)
            height = -height;

        if (width <= 0 || height <= 0)
            throw new FormatException("the BMP image has no size");

        int bytes = bits / 8;
        int stride = (width * bytes + 3) / 4 * 4;

        if (offset + stride * (height - 1) + width * bytes > data.Length)
            throw new FormatException("the BMP image is cut");

        bool hasAlpha = false;
        if (bits == 32)
        {
            for (int y = 0; y < height && !hasAlpha; y++)
                for (int x = 0; x < width; x++)
                    if (data[offset + y * stride + x * 4 + 3] != 0) { hasAlpha = true; break; }
        }

        Bitmap bitmap = new Bitmap(width, height);

        for (int y = 0; y < height; y++)
        {
            int row = offset + (topDown ? y : height - 1 - y) * stride;

            for (int x = 0; x < width; x++)
            {
                int o = row + x * bytes;
                int a = (bits == 32 && hasAlpha) ? data[o + 3] : 255;

                bitmap.SetRaw(x, y, Color.FromArgb(a, data[o + 2], data[o + 1], data[o]).ToPremultiplied());
            }
        }

        return bitmap;
    }

    private static int ReadInt(byte[] data, int pos) => data[pos] | (data[pos + 1] << 8) | (data[pos + 2] << 16) | (data[pos + 3] << 24);

    private static void WriteInt(byte[] data, int pos, int value)
    {
        data[pos] = (byte)value;
        data[pos + 1] = (byte)(value >> 8);
        data[pos + 2] = (byte)(value >> 16);
        data[pos + 3] = (byte)(value >> 24);
    }
}
