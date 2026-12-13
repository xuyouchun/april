// EXPECT_WARNING none

/* EXPECT

done

*/

import System;

using System;

class Box
{
    public Int32 f;
    public void Run() { }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Box b = new Box();
        b.f = 1;
        b.Run();
        Console.WriteLine("done");
    }
}
