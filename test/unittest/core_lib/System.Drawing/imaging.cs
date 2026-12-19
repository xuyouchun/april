/* EXPECT
000064 350B67 6A166A 9F216D D42C70
1D4769 52526C 875D6F BC6872 F17375
3A8E6E 6F9971 A4A474 D9AF77 0EBA7A
57D573 8CE076 C1EB79 F6F67C 2B017F
741C78 A9277B DE327E 133D81 484884
png 16x9 True
bmp 16x9 True
not png
*/

import System;
import System.Drawing;

using System;
using System.Drawing;
using System.Drawing.Imaging;

class Program
{
    // A PNG of 5 x 5 pixels, RGB, each row with another filter (None, Sub, Up, Average, Paeth), made by zlib of Python.
    private static UInt8[] Sample = new UInt8[] { 137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82, 0, 0, 0, 5, 0, 0, 0, 5, 8, 2, 0, 0, 0, 2, 13, 177, 178, 0, 0, 0, 59, 73, 68, 65, 84, 120, 156, 99, 96, 96, 72, 49, 229, 78, 207, 18, 203, 154, 175, 152, 123, 69, 167, 128, 81, 214, 61, 211, 148, 155, 25, 142, 152, 100, 221, 89, 145, 17, 179, 85, 159, 141, 166, 38, 11, 4, 173, 212, 100, 97, 1, 9, 115, 51, 67, 144, 169, 59, 51, 0, 82, 182, 12, 200, 35, 120, 153, 77, 0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130 };

    [EntryPoint]
    public static void Main()
    {
        Bitmap b = Png.Decode(Sample);
        for (Int32 y = 0; y < b.Height; y++)
        {
            String line = "";
            for (Int32 x = 0; x < b.Width; x++)
            {
                Color c = b.GetPixel(x, y);
                line += (x > 0 ? " " : "") + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
            }
            Console.WriteLine(line);
        }

        // Round trips with alpha: PNG (exact) and BMP (exact for the straight alpha of the pixels that stay the same after the premultiplication).
        Bitmap a = new Bitmap(16, 9);
        Graphics g = new Graphics(a);
        g.FillRectangle(Color.FromArgb(255, 10, 20, 30), 0, 0, 8, 9);
        g.FillRectangle(Color.FromArgb(128, 200, 100, 50), 4, 2, 10, 5);
        g.FillRoundedRectangle(Color.FromArgb(90, 0, 255, 0), 1, 1, 12, 7, 3);

        Bitmap p = Png.Decode(Png.Encode(a));
        Bitmap m = Bmp.Decode(Bmp.Encode(a));
        Console.WriteLine("png " + p.Width + "x" + p.Height + " " + (p.Checksum() == a.Checksum()));
        Console.WriteLine("bmp " + m.Width + "x" + m.Height + " " + (m.Checksum() == a.Checksum()));

        try { Png.Decode(new UInt8[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }); } catch (FormatException e) { Console.WriteLine("not png"); }
    }
}
