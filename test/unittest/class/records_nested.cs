// A record that is declared in a type: a private one (no modifier) that is used inside its own body, and a generic one.

/* EXPECT

3
5
True
done

*/

import System;

using System;
using language records; using language csharp;

class Program
{
    record class Point(Int32 X, Int32 Y);

    public record class Box<T>(T Value);

    [EntryPoint]
    public static void Main()
    {
        Point p = new Point(1, 2);
        Console.WriteLine(p.X + p.Y);

        Box<Int32> b = new Box<Int32>(5);
        Console.WriteLine(b.Value);
        Console.WriteLine(b == new Box<Int32>(5));
        Console.WriteLine("done");
    }
}
