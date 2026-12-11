// The language c: nint and nuint (System.NInt, System.NUInt: the integers of the width of the machine), and sizeof. The sizeof of a type that a
// keyword names (int, long, double ...) is a constant Int32: it can be the value of a const, and the length of an inline array. The sizeof of a
// pointer, of nint, of nuint is the size of the machine that runs the program (it is not a constant), the one of a struct depends on its fields.

/* EXPECT

nint 14 56 True True
pointer 11 -22 -22
const 4 16 16 4
nested 4 True
cast 10 20

*/

import System;

using System;
using System.Runtime;
using language c; using language csharp;

struct Pair
{
    public int A;
    public long B;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        <%c
        {
            nint a = 5;
            nuint b = 7;
            nint c = a * 3 - 1;
            nuint d = b << 3;
            Console.WriteLine("nint " + c + " " + d + " " + (sizeof(nint) == sizeof(void*)) + " " + (sizeof(nuint) == sizeof(void*)));

            nint* p = (nint*)NativeMemory.Alloc(2 * sizeof(nint));
            p[0] = 11; p[1] = -22;
            Console.WriteLine("pointer " + p[0] + " " + p[1] + " " + *(p + 1));
            NativeMemory.Free(p);

            const int n = sizeof(int);
            const int m = sizeof(long) * 2;
            int buf[n];
            long buf2[m];
            buf[3] = 4; buf2[15] = 16;
            Console.WriteLine("const " + n + " " + m + " " + buf2[15] + " " + buf[3]);

            int grid[sizeof(short) * 2][sizeof(char)];
            grid[3][1] = 4;
            Console.WriteLine("nested " + grid[3][1] + " " + (sizeof(Pair) >= 12));

            nint* q = (nint*)NativeMemory.Alloc(sizeof(nint));
            *q = (nint)10;
            nuint e = (nuint)(*q) * 2;
            Console.WriteLine("cast " + *q + " " + e);
            NativeMemory.Free(q);
        }
        %>
    }
}
