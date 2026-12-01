/* EXPECT_ERROR cannot convert null to the type */

import System;

using System;

struct Point { public Int32 X; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // A struct (and so a delegate) has no null.
        Point p = (Point)null;
        Console.WriteLine(p.X);
    }
}
