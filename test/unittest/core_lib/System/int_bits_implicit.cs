// UInt<Size> and Int<Size>: the numbers of the other types are converted implicitly when they fit the width (OverflowException when they do not);
// Truncate gives the lowest bits.

/* EXPECT

The sum of 10 and 20 is 30
200 -100 7
True
overflow overflow overflow overflow
44 -56 4294967295 15
1
5 -3 15

*/

import System; using language literals;

using System;
using System.Numerics;

class Program
{
    static String Try(Func<Object> f)
    {
        try
        {
            f();
            return "fits";
        }
        catch (OverflowException)
        {
            return "overflow";
        }
    }

    [EntryPoint]
    public static void Main()
    {
        typedef Number = Int<360>;
        Number a = 10, b = 20;
        Number c = a + b;
        Console.WriteLine($"The sum of {a} and {b} is {c}");

        UInt<8> u = 200;
        Int<8> s = -100;
        UInt<100> big = 7;
        Console.WriteLine(u + " " + s + " " + big);

        // A literal in an expression: the operators of the type take it.
        Int<24> x = 5;
        Console.WriteLine((x + 3 == 8) && (x * 2 > 9) && (x - 10 < 0));

        // The values that do not fit.
        UInt<4> small = 0;
        Int<8> signed = 0;
        String r1 = Try(() => { small = 16; return small; });
        String r2 = Try(() => { signed = 128; return signed; });
        String r3 = Try(() => { UInt<8> n = -1; return n; });
        String r4 = Try(() => { Int<8> n = (UInt64)200; return n; });
        Console.WriteLine(r1 + " " + r2 + " " + r3 + " " + r4);

        Console.WriteLine(UInt<8>.Truncate(300).ToString() + " " + Int<8>.Truncate(200).ToString() + " " + UInt<32>.Truncate(-1).ToString() + " "
                + UInt<4>.Truncate(-1).ToString());

        UInt<1> one = 1;
        Console.WriteLine(one);

        Int<3> m = -3;
        Console.WriteLine(UInt<64>.MaxValue.PopCount() / 12 + " " + m + " " + (UInt<16>)15);
    }
}
