/* EXPECT
True True
*/

import System;
import System.Drawing;
using System;
using System.Drawing;
class Program
{
    static Int32 Ink(String t)
    {
        Bitmap b = new Bitmap(60, 30);
        Graphics g = new Graphics(b);
        g.Clear(Color.White);
        g.DrawString(t, new Font("Consolas", 16), Color.Black, 2, 2);
        Int32 n = 0, h = 0;
        for (Int32 y = 0; y < 30; y++)
            for (Int32 x = 0; x < 60; x++)
                if (b.GetPixel(x, y) != Color.White) { n++; h = h * 31 + x * 7 + y; }
        return h;
    }
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine((Ink("中") != Ink("国")) + " " + (Ink("中") != Ink("a")));
    }
}
