/* EXPECT_ERROR Pack of \[StructLayout\] */

import System;

using System;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential, Pack = 3)]
struct Bad
{
    public Int32 A;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
