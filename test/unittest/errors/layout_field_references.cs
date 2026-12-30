/* EXPECT_ERROR cannot have references */

import System;

using System;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
struct Bad
{
    public Int32 A;
    public String Name;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
