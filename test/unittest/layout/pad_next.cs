// `pad n;` is `Type : n;` without a name, `next Type;` is `Type : 0;`.
/* EXPECT

8 1 5 3 9
8 1 5 3 9

*/

import System;

using System;
using System.Runtime.InteropServices;
using language csharp; using language layout;

struct A { UInt32 a : 1; pad 2; UInt32 b : 3; next UInt32; UInt32 c : 4; }
struct B { UInt32 a : 1; UInt32 : 2; UInt32 b : 3; UInt32 : 0; UInt32 c : 4; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        A a = new A(); a.a = 1; a.b = 5; a.c = 3;
        Console.WriteLine(Marshal.SizeOf<A>() + " " + a.a + " " + a.b + " " + a.c + " " + (a.a + a.b + a.c));
        B b = new B(); b.a = 1; b.b = 5; b.c = 3;
        Console.WriteLine(Marshal.SizeOf<B>() + " " + b.a + " " + b.b + " " + b.c + " " + (b.a + b.b + b.c));
    }
}
