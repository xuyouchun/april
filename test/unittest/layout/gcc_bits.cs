// `using language layout(abi: gcc)`: the bits of a run follow each other whatever the types are; a field does not cross a boundary of its own type.
/* EXPECT

8 2 2 8
-3 15 3 33 5
1 2 3

*/

import System;

using System;
using System.Runtime.InteropServices;
using language csharp; using language layout(abi: gcc);

struct Signed { Int32 a : 3; Int32 b : 5; UInt8 c : 2; UInt8 d : 6; Int32 : 0; Int32 e : 4; }
struct Small { UInt8 a : 3; UInt8 b : 3; UInt8 c : 3; UInt8 d : 1; }
struct Cross { UInt8 a : 6; UInt16 b : 4; UInt8 c : 2; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Marshal.SizeOf<Signed>() + " " + Marshal.SizeOf<Small>() + " " + Marshal.SizeOf<Cross>() + " " + Marshal.SizeOf<Signed>());
        Signed s = new Signed();
        s.a = -3; s.b = 15; s.c = 3; s.d = 33; s.e = 5;
        Console.WriteLine(s.a + " " + s.b + " " + s.c + " " + s.d + " " + s.e);
        Small m = new Small();
        m.a = 1; m.b = 2; m.c = 3;
        Console.WriteLine(m.a + " " + m.b + " " + m.c);
    }
}
