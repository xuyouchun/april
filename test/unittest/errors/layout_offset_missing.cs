/* EXPECT_ERROR needs \[FieldOffset\] */

import System;

using System;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Explicit)]
struct Bad
{
    [FieldOffset(0)] public Int32 A;
    public Int32 B;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
