/* EXPECT_ERROR cannot have \[StructLayout\] */

import System;

using System;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
struct Bad<T>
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
