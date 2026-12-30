/* EXPECT_ERROR \[FieldOffset\] is for */

import System;

using System;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
struct Bad
{
    [FieldOffset(0)] public Int32 A;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
