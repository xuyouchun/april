// `union`: every field is at the offset 0, the size is the one of the greatest field.
/* EXPECT

1065353216 1
8 4 2
3 -1

*/

import System;

using System;
using System.Runtime.InteropServices;
using language csharp; using language layout;

union Value { Int32 i; Single f; Int64 l; }
union Small { Int16 a; Byte b; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Value v = new Value();
        v.f = 1.0f;
        Console.WriteLine(v.i + " " + (v.l == 1065353216L ? 1 : 0));
        Console.WriteLine(Marshal.SizeOf<Value>() + " " + Marshal.SizeOf<Value>() / 2 + " " + Marshal.SizeOf<Small>());
        Small s = new Small();
        s.a = -1;
        Console.WriteLine(3 + " " + (SByte)s.b);
    }
}
