/*
 *  System.Resources.dll
 *
 *  ResourceData: what the code that the language `res` makes (Language/Res.dialect) calls to turn the text of a resource into its value: the bytes of a
 *  base64 or hex text, and the bitmap of the bytes of an image (the format is told by the first bytes of it: PNG or BMP).
 */

using System;
using System.Drawing;
using Imaging;

public static class ResourceData
{
    // The bytes of a text of base64 (blanks are allowed).
    public static byte[] Base64(string text)
    {
        return Convert.FromBase64String(text);
    }

    // The bytes of a text of hex digits (blanks are allowed).
    public static byte[] Hex(string text)
    {
        int count = 0;
        for (int i = 0; i < text.Length; i++)
            if (IsHex(text[i]))
                count++;

        if (count % 2 != 0)
            throw new ArgumentException("a text of hex digits has an even count of them");

        byte[] data = new byte[count / 2];
        int high = -1, at = 0;
        for (int i = 0; i < text.Length; i++)
        {
            int d = Digit(text[i]);
            if (d < 0)
                continue;

            if (high < 0)
                high = d;
            else
            {
                data[at++] = (byte)(high * 16 + d);
                high = -1;
            }
        }

        return data;
    }

    private static bool IsHex(char c) => Digit(c) >= 0;

    private static int Digit(char c)
    {
        if (c >= '0' && c <= '9') return c - '0';
        if (c >= 'a' && c <= 'f') return c - 'a' + 10;
        if (c >= 'A' && c <= 'F') return c - 'A' + 10;
        return -1;
    }

    // The format of an image by its first bytes: "png", "bmp", or "" when it is not one that is known.
    public static string ImageFormat(byte[] data)
    {
        if (data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
            return "png";

        if (data.Length >= 2 && data[0] == 0x42 && data[1] == 0x4D)
            return "bmp";

        return "";
    }

    public static Bitmap Image(byte[] data)
    {
        string format = ImageFormat(data);
        if (format == "png")
            return Imaging.Png.Decode(data);

        if (format == "bmp")
            return Imaging.Bmp.Decode(data);

        throw new ArgumentException("the bytes are not an image of a format that is known (png, bmp)");
    }
}
