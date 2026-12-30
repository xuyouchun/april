// `struct` with bit fields: the bits of the fields of the same size go one after the other, a different size, `: 0` and a field that does not fit begin a new unit.
/* EXPECT

1 5 200 4
-3 15 3 33 5
12 8
5 -11

*/

import System;

using System;
using System.Runtime.InteropServices;
using language csharp; using language layout;

struct Flags { UInt32 ready : 1; UInt32 mode : 3; UInt32 : 4; UInt32 count : 8; }
struct Signed { Int32 a : 3; Int32 b : 5; UInt8 c : 2; UInt8 d : 6; Int32 : 0; Int32 e : 4; }
struct Wide { UInt32 a : 20; UInt32 b : 20; }
union Mixed { Int32 whole; UInt32 low : 4; Int32 high : 8; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Flags f = new Flags();
        f.ready = 1; f.mode = 5; f.count = 200;
        Console.WriteLine(f.ready + " " + f.mode + " " + f.count + " " + Marshal.SizeOf<Flags>());
        Signed s = new Signed();
        s.a = -3; s.b = 15; s.c = 3; s.d = 33; s.e = 5;
        Console.WriteLine(s.a + " " + s.b + " " + s.c + " " + s.d + " " + s.e);
        Console.WriteLine(Marshal.SizeOf<Signed>() + " " + Marshal.SizeOf<Wide>());
        Mixed m = new Mixed();
        m.whole = 0x1F5;
        Console.WriteLine(m.low + " " + m.high);
    }
}
