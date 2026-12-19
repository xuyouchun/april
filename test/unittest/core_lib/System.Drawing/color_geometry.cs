/* EXPECT
2155872256
Color [A=128, R=255, G=0, B=0]
Color [A=255, R=51, G=102, B=153]
Color [A=255, R=128, G=128, B=128]
True
True
range
{X=5, Y=5, Width=5, Height=5}
{X=0, Y=0, Width=15, Height=15}
True
True False
{X=4, Y=6}
*/

import System;
import System.Drawing;

using System;
using System.Drawing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Color c = Color.FromArgb(128, 255, 0, 0);
        Console.WriteLine(c.ToPremultiplied());
        Console.WriteLine(Color.FromPremultiplied(c.ToPremultiplied()));
        Console.WriteLine(Color.FromArgb(unchecked((Int32)0xFF336699)));
        Console.WriteLine(Color.White.Lerp(Color.Black, 0.5f));
        Console.WriteLine(Color.Red == Color.FromArgb(255, 255, 0, 0));
        Console.WriteLine(Color.Transparent.IsTransparent);

        try { Color.FromArgb(256, 0, 0, 0); } catch (ArgumentException e) { Console.WriteLine("range"); }

        Rectangle a = new Rectangle(0, 0, 10, 10), b = new Rectangle(5, 5, 10, 10);
        Console.WriteLine(Rectangle.Intersect(a, b));
        Console.WriteLine(Rectangle.Union(a, b));
        Console.WriteLine(Rectangle.Intersect(a, new Rectangle(20, 20, 5, 5)).IsEmpty);
        Console.WriteLine(a.Contains(9, 9) + " " + a.Contains(10, 10));
        Console.WriteLine(new Point(1, 2) + new Size(3, 4));
    }
}

