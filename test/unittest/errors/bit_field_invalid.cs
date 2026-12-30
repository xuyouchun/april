/* EXPECT_ERROR needs the name of a field of the type */

import System;

using System;
using System.Runtime.InteropServices;

struct Bad
{
    public UInt32 bits;
    [BitField("missing", 0, 3)] public UInt32 Mode { get; set; }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
