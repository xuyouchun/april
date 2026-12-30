/* EXPECT_ERROR is not negative */

import System;

using System;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Explicit)]
struct Bad
{
    [FieldOffset(-4)] public Int32 A;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
