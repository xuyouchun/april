/* EXPECT
red 100
clip {X=0, Y=0, Width=8, Height=8} blue 64
blue at Color [A=255, R=0, G=0, B=255] True
Color [A=255, R=127, G=127, B=127]
black 18
green 21
Color [A=255, R=0, G=0, B=0] Color [A=255, R=255, G=255, B=255]
font builtin 9 7 30 0
text 54 True 2945965666
12x12 Color [A=255, R=255, G=0, B=0] Color [A=255, R=255, G=0, B=0]
True
disposed
*/

import System;
import System.Drawing;

using System;
using System.Drawing;

class Program
{
    private static Int32 Count(Bitmap b, Color c)
    {
        Int32 n = 0;
        for (Int32 y = 0; y < b.Height; y++)
            for (Int32 x = 0; x < b.Width; x++)
                if (b.GetPixel(x, y) == c)
                    n++;
        return n;
    }

    [EntryPoint]
    public static void Main()
    {
        Bitmap b = new Bitmap(40, 30);
        Graphics g = new Graphics(b);
        g.Clear(Color.White);

        // Rectangles, the clip and the translation.
        g.FillRectangle(Color.Red, 2, 2, 10, 10);
        Console.WriteLine("red " + Count(b, Color.Red));
        g.Save();
        g.Translate(20, 10);
        g.IntersectClip(new Rectangle(0, 0, 8, 8));
        g.FillRectangle(Color.Blue, -5, -5, 100, 100);
        Console.WriteLine("clip " + g.Clip + " blue " + Count(b, Color.Blue));
        g.Restore();
        Console.WriteLine("blue at " + b.GetPixel(20, 10) + " " + (b.GetPixel(28, 10) == Color.White));

        // Alpha blending: half transparent black over white is gray.
        g.FillRectangle(Color.FromArgb(128, 0, 0, 0), 0, 20, 4, 4);
        Console.WriteLine(b.GetPixel(1, 21));

        // Outlines and lines.
        g.DrawRectangle(new Pen(Color.Black), 0, 14, 6, 5);
        Console.WriteLine("black " + Count(b, Color.Black));
        g.DrawLine(new Pen(Color.Green), 10, 25, 30, 25);
        Console.WriteLine("green " + Count(b, Color.Green));

        // The gradient: the first and the last rows are the colors of the ends.
        Bitmap gb = new Bitmap(4, 11);
        new Graphics(gb).FillRectangle(new LinearGradientBrush(Color.Black, Color.White, true), 0, 0, 4, 11);
        Console.WriteLine(gb.GetPixel(0, 0) + " " + gb.GetPixel(0, 10));

        // The builtin font: the same pixels everywhere.
        Font f = Font.Builtin(9);
        Console.WriteLine("font " + f.Family + " " + f.Height + " " + f.Ascent + " " + f.MeasureWidth("Hello") + " " + f.MeasureWidth(""));
        Bitmap t = new Bitmap(60, 12);
        Graphics tg = new Graphics(t);
        tg.Clear(Color.White);
        Int32 w = tg.DrawString("April 1.0", f, Color.Black, 1, 1);
        Console.WriteLine("text " + w + " " + (Count(t, Color.Black) > 0) + " " + t.Checksum());

        // Bitmaps: copy, crop, scale.
        Bitmap c = b.Crop(new Rectangle(0, 0, 12, 12));
        Console.WriteLine(c.Width + "x" + c.Height + " " + c.GetPixel(3, 3) + " " + b.Scale(80, 60, false).GetPixel(5, 5));
        Bitmap d = new Bitmap(40, 30);
        new Graphics(d).DrawImage(b, 0, 0);
        Console.WriteLine(d.Checksum() == b.Checksum());

        b.Dispose();
        try { b.Clear(Color.Red); } catch (ObjectDisposedException e) { Console.WriteLine("disposed"); }
    }
}
