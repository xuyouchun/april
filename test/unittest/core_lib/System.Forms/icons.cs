/* EXPECT
rect inside 255
rect edge 128
rect outside 0
hole 0
round corner less True
stroke width 3 mid 255
kinds 111
blank 0
deterministic True
dark differs True
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;

// GraphicsPath, Graphics.FillPath/DrawPath and the icons: the coverage of the edges is exact, every icon draws something, and the same icon is the same pixels.
class Program
{
    static Int32 Alpha(Bitmap b, Int32 x, Int32 y) => (Int32)(b.GetRaw(x, y) >> 24);

    static Boolean Blank(Bitmap b)
    {
        for (Int32 y = 0; y < b.Height; y++)
        {
            for (Int32 x = 0; x < b.Width; x++)
            {
                if (Alpha(b, x, y) != 0)
                    return false;
            }
        }

        return true;
    }

    [EntryPoint]
    public static void Main()
    {
        Bitmap bmp = new Bitmap(20, 20);
        Graphics g = new Graphics(bmp);

        GraphicsPath p = new GraphicsPath();
        p.AddRectangle(2, 2, 6, 6.5f);
        g.FillPath(Color.Black, p);
        Console.WriteLine("rect inside " + Alpha(bmp, 4, 4));
        Console.WriteLine("rect edge " + Alpha(bmp, 4, 8));
        Console.WriteLine("rect outside " + Alpha(bmp, 10, 10));

        // A shape that goes round the other way is a hole.
        Bitmap b2 = new Bitmap(20, 20);
        Graphics g2 = new Graphics(b2);
        GraphicsPath q = new GraphicsPath();
        q.AddRectangle(1, 1, 16, 16);
        q.AddPolygon(new float[] { 5, 5, 5, 12, 12, 12, 12, 5 });
        g2.FillPath(Color.Black, q);
        Console.WriteLine("hole " + Alpha(b2, 8, 8));

        Bitmap b3 = new Bitmap(20, 20);
        GraphicsPath r = new GraphicsPath();
        r.AddRoundedRectangle(2, 2, 12, 12, 5);
        new Graphics(b3).FillPath(Color.Black, r);
        Console.WriteLine("round corner less " + (Alpha(b3, 2, 2) < 100));

        Bitmap b4 = new Bitmap(20, 20);
        GraphicsPath l = new GraphicsPath();
        l.MoveTo(2, 10);
        l.LineTo(18, 10);
        new Graphics(b4).DrawPath(new Pen(Color.Black, 3), l, false);
        Console.WriteLine("stroke width 3 mid " + Alpha(b4, 10, 10));

        Int32 blanks = 0;
        Console.WriteLine("kinds " + Icons.Count);
        for (Int32 i = 0; i < Icons.Count; i++)
        {
            if (Blank(Icons.Get((IconKind)i, 16, Color.Black)) || Blank(Icons.Get((IconKind)i, 32, Color.Black)))
                blanks++;
        }

        Console.WriteLine("blank " + blanks);

        Bitmap one = new Bitmap(16, 16), two = new Bitmap(16, 16);
        Icons.DrawDirect(new Graphics(one), IconKind.Settings, 0, 0, 16, Color.Black);
        Icons.DrawDirect(new Graphics(two), IconKind.Settings, 0, 0, 16, Color.Black);
        Console.WriteLine("deterministic " + (one.Checksum() == two.Checksum()));

        Console.WriteLine("dark differs " + (Icons.Get(IconKind.File, 16, Color.Black).Checksum() != Icons.Get(IconKind.File, 16, Color.White).Checksum()));
    }
}
