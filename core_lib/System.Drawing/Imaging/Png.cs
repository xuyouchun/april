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
    private static byte[] __signature = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };

    public static byte[] Encode(Bitmap bitmap)
    {
        int w = bitmap.Width, h = bitmap.Height;
        uint[] argb = bitmap.ToArgbArray();

        // The rows with a byte of the filter (1: Sub) at the beginning.
        byte[] raw = new byte[h * (1 + w * 4)];
        int pos = 0;

        for (int y = 0; y < h; y++)
        {
            raw[pos++] = 1;
            int rowStart = pos;

            for (int x = 0; x < w; x++)
            {
                long v = argb[y * w + x];
                int a = (int)((v >> 24) & 0xFF), r = (int)((v >> 16) & 0xFF), g = (int)((v >> 8) & 0xFF), b = (int)(v & 0xFF);

                if (x == 0)
                {
                    raw[pos] = (byte)r; raw[pos + 1] = (byte)g; raw[pos + 2] = (byte)b; raw[pos + 3] = (byte)a;
                }

                pos += 4;
            }

            // The Sub filter needs the previous pixel of the unfiltered row: it is made in a second pass from the argb values.
            for (int x = w - 1; x >= 1; x--)
            {
                long v = argb[y * w + x], u = argb[y * w + x - 1];
                int o = rowStart + x * 4;

                raw[o] = (byte)(((v >> 16) & 0xFF) - ((u >> 16) & 0xFF));
                raw[o + 1] = (byte)(((v >> 8) & 0xFF) - ((u >> 8) & 0xFF));
                raw[o + 2] = (byte)((v & 0xFF) - (u & 0xFF));
                raw[o + 3] = (byte)(((v >> 24) & 0xFF) - ((u >> 24) & 0xFF));
            }
        }

        MemoryStream compressed = new MemoryStream();
        using (ZLibStream z = new ZLibStream(compressed, CompressionLevel.Optimal, true))
            z.Write(raw, 0, raw.Length);

        MemoryStream result = new MemoryStream();
        result.Write(__signature, 0, 8);

        byte[] header = new byte[13];
        WriteInt(header, 0, w);
        WriteInt(header, 4, h);
        header[8] = 8;          // bits
        header[9] = 6;          // RGBA
        WriteChunk(result, "IHDR", header);
        WriteChunk(result, "IDAT", compressed.ToArray());
        WriteChunk(result, "IEND", new byte[0]);

        return result.ToArray();
    }

    public static void Save(Bitmap bitmap, string path)
    {
        File.WriteAllBytes(path, Encode(bitmap));
    }

    public static Bitmap Load(string path) => Decode(File.ReadAllBytes(path));

    public static Bitmap Decode(byte[] data)
    {
        if (data.Length < 8)
            throw new FormatException("not a PNG image");

        for (int i = 0; i < 8; i++)
            if (data[i] != __signature[i])
                throw new FormatException("not a PNG image");

        int pos = 8, width = 0, height = 0, depth = 0, colorType = 0;
        MemoryStream idat = new MemoryStream();
        byte[] palette = new byte[0];
        byte[] alphas = new byte[0];

        while (pos + 8 <= data.Length)
        {
            int length = ReadInt(data, pos);
            string type = "" + (char)data[pos + 4] + (char)data[pos + 5] + (char)data[pos + 6] + (char)data[pos + 7];
            int body = pos + 8;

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
                palette = new byte[length];
                for (int i = 0; i < length; i++) palette[i] = data[body + i];
            }
            else if (type == "tRNS")
            {
                alphas = new byte[length];
                for (int i = 0; i < length; i++) alphas[i] = data[body + i];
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

        int channels;
        switch (colorType)
        {
            case 0: channels = 1; break;
            case 2: channels = 3; break;
            case 3: channels = 1; if (depth != 8) throw new NotSupportedException("palette of 16 bits"); break;
            case 4: channels = 2; break;
            case 6: channels = 4; break;
            default: throw new FormatException("unknown color type of PNG: " + colorType);
        }

        int bytesPerPixel = channels * depth / 8;
        int stride = width * bytesPerPixel;

        // The data of the pixels.
        byte[] raw = new byte[height * (stride + 1)];
        idat.Position = 0;
        using (ZLibStream z = new ZLibStream(idat, CompressionMode.Decompress, true))
        {
            int got = 0;
            while (got < raw.Length)
            {
                int n = z.Read(raw, got, raw.Length - got);
                if (n <= 0)
                    break;

                got += n;
            }

            if (got < raw.Length)
                throw new FormatException("the data of the PNG image is too short");
        }

        // The filters, in place: each row loses its first byte.
        byte[] rows = new byte[height * stride];
        for (int y = 0; y < height; y++)
        {
            int filter = raw[y * (stride + 1)];
            int src = y * (stride + 1) + 1, dst = y * stride, up = (y - 1) * stride;

            for (int i = 0; i < stride; i++)
            {
                int x = raw[src + i];
                int a = i >= bytesPerPixel ? rows[dst + i - bytesPerPixel] : 0;
                int b = y > 0 ? rows[up + i] : 0;
                int c = (y > 0 && i >= bytesPerPixel) ? rows[up + i - bytesPerPixel] : 0;
                int v;

                switch (filter)
                {
                    case 0: v = x; break;
                    case 1: v = x + a; break;
                    case 2: v = x + b; break;
                    case 3: v = x + (a + b) / 2; break;
                    case 4: v = x + Paeth(a, b, c); break;
                    default: throw new FormatException("unknown filter of PNG: " + filter);
                }

                rows[dst + i] = (byte)(v & 0xFF);
            }
        }

        Bitmap bitmap = new Bitmap(width, height);
        int step = depth / 8;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int o = y * stride + x * bytesPerPixel;
                int r, g, b, a = 255;

                switch (colorType)
                {
                    case 0:
                        r = g = b = rows[o];
                        break;
                    case 2:
                        r = rows[o]; g = rows[o + step]; b = rows[o + 2 * step];
                        break;
                    case 3:
                        int index = rows[o];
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

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);

        if (pa <= pb && pa <= pc) return a;
        if (pb <= pc) return b;
        return c;
    }

    private static int ReadInt(byte[] data, int pos) => (data[pos] << 24) | (data[pos + 1] << 16) | (data[pos + 2] << 8) | data[pos + 3];

    private static void WriteInt(byte[] data, int pos, int value)
    {
        data[pos] = (byte)(value >> 24);
        data[pos + 1] = (byte)(value >> 16);
        data[pos + 2] = (byte)(value >> 8);
        data[pos + 3] = (byte)value;
    }

    private static void WriteChunk(MemoryStream stream, string type, byte[] body)
    {
        byte[] head = new byte[8];
        WriteInt(head, 0, body.Length);
        for (int i = 0; i < 4; i++)
            head[4 + i] = (byte)type[i];

        stream.Write(head, 0, 8);
        stream.Write(body, 0, body.Length);

        uint crc = Crc32.Update(0, head, 4, 4);
        crc = Crc32.Update(crc, body, 0, body.Length);

        byte[] tail = new byte[4];
        WriteInt(tail, 0, (int)(long)crc);
        stream.Write(tail, 0, 4);
    }
}
