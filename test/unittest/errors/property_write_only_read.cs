/* EXPECT_ERROR has no get accessor: it cannot be read */

import System;

using System;

class P
{
    int v;
    public int W { set { v = value; } }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        P p = new P();
        p.W = 3;
        Int32 x = p.W;
        Console.WriteLine(x);
    }
}
