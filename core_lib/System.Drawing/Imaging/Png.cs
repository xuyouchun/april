/*
 *  System.Drawing.dll
 *
 *  Png: reads and writes PNG images. Reading: 8 and 16 bits for each channel, the color types gray, gray+alpha, RGB, RGBA and palette (with tRNS), all the
 *  filters, not interlaced. Writing: RGBA of 8 bits, the filter Sub for each row.
 */

import System;

using System;
using System.IO;
using System.IO.Compression;
using System.IO.Hashing;

namespace Imaging;

public static class Png
{
    private static UInt8[] __signature = new UInt8[] { 137, 80, 78, 71, 13, 10, 26, 10 };

    public static UInt8[] Encode(Bitmap bitmap)
    {
        Int32 w = bitmap.Width, h = bitmap.Height;
        UInt32[] argb = bitmap.ToArgbArray();

        // The rows with a byte of the filter (1: Sub) at the beginning.
        UInt8[] raw = new UInt8[h * (1 + w * 4)];
        Int32 pos = 0;

        for (Int32 y = 0; y < h; y++)
        {
            raw[pos++] = 1;
            Int32 rowStart = pos;

            for (Int32 x = 0; x < w; x++)
            {
                Int64 v = argb[y * w + x];
                Int32 a = (Int32)((v >> 24) & 0xFF), r = (Int32)((v >> 16) & 0xFF), g = (Int32)((v >> 8) & 0xFF), b = (Int32)(v & 0xFF);

                if (x == 0)
                {
                    raw[pos] = (UInt8)r; raw[pos + 1] = (UInt8)g; raw[pos + 2] = (UInt8)b; raw[pos + 3] = (UInt8)a;
                }

                pos += 4;
            }

            // The Sub filter needs the previous pixel of the unfiltered row: it is made in a second pass from the argb values.
            for (Int32 x = w - 1; x >= 1; x--)
            {
                Int64 v = argb[y * w + x], u = argb[y * w + x - 1];
                Int32 o = rowStart + x * 4;

                raw[o] = (UInt8)(((v >> 16) & 0xFF) - ((u >> 16) & 0xFF));
                raw[o + 1] = (UInt8)(((v >> 8) & 0xFF) - ((u >> 8) & 0xFF));
                raw[o + 2] = (UInt8)((v & 0xFF) - (u & 0xFF));
                raw[o + 3] = (UInt8)(((v >> 24) & 0xFF) - ((u >> 24) & 0xFF));
            }
        }

        MemoryStream compressed = new MemoryStream();
        using (ZLibStream z = new ZLibStream(compressed, CompressionLevel.Optimal, true))
            z.Write(raw, 0, raw.Length);

        MemoryStream result = new MemoryStream();
        result.Write(__signature, 0, 8);

        UInt8[] header = new UInt8[13];
        WriteInt(header, 0, w);
        WriteInt(header, 4, h);
        header[8] = 8;          // bits
        header[9] = 6;          // RGBA
        WriteChunk(result, "IHDR", header);
        WriteChunk(result, "IDAT", compressed.ToArray());
        WriteChunk(result, "IEND", new UInt8[0]);

        return result.ToArray();
    }

    public static Void Save(Bitmap bitmap, String path)
    {
        File.WriteAllBytes(path, Encode(bitmap));
    }

    public static Bitmap Load(String path) => Decode(File.ReadAllBytes(path));

    public static Bitmap Decode(UInt8[] data)
    {
        if (data.Length < 8)
            throw new FormatException("not a PNG image");

        for (Int32 i = 0; i < 8; i++)
            if (data[i] != __signature[i])
                throw new FormatException("not a PNG image");

        Int32 pos = 8, width = 0, height = 0, depth = 0, colorType = 0;
        MemoryStream idat = new MemoryStream();
        UInt8[] palette = new UInt8[0];
        UInt8[] alphas = new UInt8[0];

        while (pos + 8 <= data.Length)
        {
            Int32 length = ReadInt(data, pos);
            String type = "" + (Char)data[pos + 4] + (Char)data[pos + 5] + (Char)data[pos + 6] + (Char)data[pos + 7];
            Int32 body = pos + 8;

            if (length < 0 || body + length + 4 > data.Length)
                throw new FormatException("the PNG image is cut");

            if (type == "IHDR")
            {
                width = ReadInt(data, body);
                height = ReadInt(data, body + 4);
                depth = data[body + 8];
                colorType = data[body + 9];

                if (data[body + 12] != 0)
                    throw new NotSupportedException("interlaced PNG images are not supported");
            }
            else if (type == "PLTE")
            {
                palette = new UInt8[length];
                for (Int32 i = 0; i < length; i++) palette[i] = data[body + i];
            }
            else if (type == "tRNS")
            {
                alphas = new UInt8[length];
                for (Int32 i = 0; i < length; i++) alphas[i] = data[body + i];
            }
            else if (type == "IDAT")
            {
                idat.Write(data, body, length);
            }
            else if (type == "IEND")
            {
                break;
            }

            pos = body + length + 4;
        }

        if (width <= 0 || height <= 0)
            throw new FormatException("the PNG image has no header");

        if (depth != 8 && depth != 16)
            throw new NotSupportedException("PNG images of " + depth + " bits are not supported");

        Int32 channels;
        switch (colorType)
        {
            case 0: channels = 1; break;
            case 2: channels = 3; break;
            case 3: channels = 1; if (depth != 8) throw new NotSupportedException("palette of 16 bits"); break;
            case 4: channels = 2; break;
            case 6: channels = 4; break;
            default: throw new FormatException("unknown color type of PNG: " + colorType);
        }

        Int32 bytesPerPixel = channels * depth / 8;
        Int32 stride = width * bytesPerPixel;

        // The data of the pixels.
        UInt8[] raw = new UInt8[height * (stride + 1)];
        idat.Position = 0;
        using (ZLibStream z = new ZLibStream(idat, CompressionMode.Decompress, true))
        {
            Int32 got = 0;
            while (got < raw.Length)
            {
                Int32 n = z.Read(raw, got, raw.Length - got);
                if (n <= 0)
                    break;

                got += n;
            }

            if (got < raw.Length)
                throw new FormatException("the data of the PNG image is too short");
        }

        // The filters, in place: each row loses its first byte.
        UInt8[] rows = new UInt8[height * stride];
        for (Int32 y = 0; y < height; y++)
        {
            Int32 filter = raw[y * (stride + 1)];
            Int32 src = y * (stride + 1) + 1, dst = y * stride, up = (y - 1) * stride;

            for (Int32 i = 0; i < stride; i++)
            {
                Int32 x = raw[src + i];
                Int32 a = i >= bytesPerPixel ? rows[dst + i - bytesPerPixel] : 0;
                Int32 b = y > 0 ? rows[up + i] : 0;
                Int32 c = (y > 0 && i >= bytesPerPixel) ? rows[up + i - bytesPerPixel] : 0;
                Int32 v;

                switch (filter)
                {
                    case 0: v = x; break;
                    case 1: v = x + a; break;
                    case 2: v = x + b; break;
                    case 3: v = x + (a + b) / 2; break;
                    case 4: v = x + Paeth(a, b, c); break;
                    default: throw new FormatException("unknown filter of PNG: " + filter);
                }

                rows[dst + i] = (UInt8)(v & 0xFF);
            }
        }

        Bitmap bitmap = new Bitmap(width, height);
        Int32 step = depth / 8;

        for (Int32 y = 0; y < height; y++)
        {
            for (Int32 x = 0; x < width; x++)
            {
                Int32 o = y * stride + x * bytesPerPixel;
                Int32 r, g, b, a = 255;

                switch (colorType)
                {
                    case 0:
                        r = g = b = rows[o];
                        break;
                    case 2:
                        r = rows[o]; g = rows[o + step]; b = rows[o + 2 * step];
                        break;
                    case 3:
                        Int32 index = rows[o];
                        if (index * 3 + 2 >= palette.Length)
                            throw new FormatException("the PNG image has a wrong color of the palette");

                        r = palette[index * 3]; g = palette[index * 3 + 1]; b = palette[index * 3 + 2];
                        if (index < alphas.Length)
                            a = alphas[index];
                        break;
                    case 4:
                        r = g = b = rows[o];
                        a = rows[o + step];
                        break;
                    default:
                        r = rows[o]; g = rows[o + step]; b = rows[o + 2 * step]; a = rows[o + 3 * step];
                        break;
                }

                bitmap.SetRaw(x, y, Color.FromArgb(a, r, g, b).ToPremultiplied());
            }
        }

        return bitmap;
    }

    private static Int32 Paeth(Int32 a, Int32 b, Int32 c)
    {
        Int32 p = a + b - c;
        Int32 pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);

        if (pa <= pb && pa <= pc) return a;
        if (pb <= pc) return b;
        return c;
    }

    private static Int32 ReadInt(UInt8[] data, Int32 pos) => (data[pos] << 24) | (data[pos + 1] << 16) | (data[pos + 2] << 8) | data[pos + 3];

    private static Void WriteInt(UInt8[] data, Int32 pos, Int32 value)
    {
        data[pos] = (UInt8)(value >> 24);
        data[pos + 1] = (UInt8)(value >> 16);
        data[pos + 2] = (UInt8)(value >> 8);
        data[pos + 3] = (UInt8)value;
    }

    private static Void WriteChunk(MemoryStream stream, String type, UInt8[] body)
    {
        UInt8[] head = new UInt8[8];
        WriteInt(head, 0, body.Length);
        for (Int32 i = 0; i < 4; i++)
            head[4 + i] = (UInt8)type[i];

        stream.Write(head, 0, 8);
        stream.Write(body, 0, body.Length);

        UInt32 crc = Crc32.Update(0, head, 4, 4);
        crc = Crc32.Update(crc, body, 0, body.Length);

        UInt8[] tail = new UInt8[4];
        WriteInt(tail, 0, (Int32)(Int64)crc);
        stream.Write(tail, 0, 4);
    }
}
