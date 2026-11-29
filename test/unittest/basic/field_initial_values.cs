// The initial values of fields: a number of another type (UInt8 b = 200, Double d = 2), a cast to a struct ((Half)1.5f), and a struct
// whose fields have initial values: new S() sets them (default(S) and the fields of a struct that have no value are zero).

/* EXPECT

1.5 2 3 4 200
5 1.5 0 0

*/

import System;

using System;

class C { public Half h = (Half)1.5f; public Double d = 2; public Single f = 3; public Int64 l = 4; public UInt8 b = 200; }

struct S { public Int32 A = 5; public Double B = 1.5; }
class Holder { public S s; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        C c = new C();
        Console.WriteLine(c.h + " " + c.d + " " + c.f + " " + c.l + " " + c.b);

        S x = new S();
        Holder h = new Holder();
        S z = default(S);
        Console.WriteLine(x.A + " " + x.B + " " + h.s.A + " " + z.A);
    }
}
