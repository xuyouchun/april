// NInt and NUInt: the constants and the checked conversions. A NInt is of 32 or 64 bits, it is known when the program runs, so an expression of
// them is a constant only when its value is the same on both machines (NInt in the range of Int32, NUInt in the range of UInt32): const fields,
// const locals, default values, case labels. Else it is made when the program runs. The checked conversions and the checked arithmetic raise
// OverflowException; the results here do not depend on the width of the machine.

/* EXPECT

const 5 11 40 -5 8 81 -6 -3 -2
const2 4000000000 2147483645 7 12 4 3
local 15 12 True
wide True True
case9 12
conv True True True True True
from True True True False True
float True True True
arith True True True True True False
inlist 3 6

*/

import System;

using System;
using language csharp;

class Program
{
    const NInt A = 5;
    const NInt B = A * 2 + 1;
    const NUInt C = (NUInt)A << 3;
    const NInt D = -A;
    const NInt E = (NInt)(A + 3);
    const NInt F = A << 4 | 1;
    const NInt G = ~A;
    const NInt H = (NInt)(-17) / 5;
    const NInt I = (NInt)(-17) % 5;

    const NUInt U = (NUInt)4000000000;
    const NInt M = (NInt)2147483647 - 2;
    const NUInt Shr = (NUInt)28 >> 2;
    const NUInt Mixed = 12 & (NUInt)13;
    const NInt Ushr = (NInt)16 >>> 2;
    const NInt Ratio = A / 2 + 1;

    static NInt Default(NInt x = 3 * 4) { return x; }

    static Boolean Overflows(Func<Int32> f)
    {
        try { f(); return false; }
        catch (OverflowException) { return true; }
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("const " + A + " " + B + " " + C + " " + D + " " + E + " " + F + " " + G + " " + H + " " + I);
        Console.WriteLine("const2 " + U + " " + M + " " + Shr + " " + Mixed + " " + Ushr + " " + Ratio);

        const NInt L = A * 3;
        const NUInt L2 = C + 4;
        NInt dflt = Default();
        Console.WriteLine("local " + L + " " + dflt + " " + (L2 == 44));

        // A value that is not the same on both machines is not a constant: it is made when the program runs.
        NInt big = A * 2000000000;
        NInt wrapped = (NInt)(A * 2000000000 - 2000000000);
        Boolean w64 = NInt.Size == 8;
        Console.WriteLine("wide " + ((Int64)big == (w64? 10000000000L : 1410065408L)) + " " + ((Int64)wrapped == (w64? 8000000000L : -589934592L)));

        Int32 sw = 9;
        switch (sw)
        {
            case A + 4: Console.WriteLine("case9 " + (A + 7)); break;
            default: Console.WriteLine("default"); break;
        }

        Int64 big64 = 5000000000;
        Int64 neg64 = -1;
        Int32 neg32 = -1;
        UInt64 ubig = 18446744073709551615;
        Double huge = 1e30;
        Double d3 = 3e9;
        Double nan = Double.NaN;
        NInt max = NInt.MaxValue;
        NInt none = -1;
        NInt min = NInt.MinValue;
        NUInt umax = NUInt.MaxValue;
        NUInt zero = 0;

        Console.WriteLine("conv " + (Overflows(() => (Int32)checked((NInt)big64)) == !w64) + " " + Overflows(() => (Int32)checked((NUInt)neg64))
            + " " + Overflows(() => (Int32)checked((NUInt)neg32)) + " " + Overflows(() => (Int32)checked((NInt)ubig))
            + " " + (Overflows(() => (Int32)checked((NUInt)ubig)) == !w64));

        Console.WriteLine("from " + (Overflows(() => checked((Int32)max)) == w64) + " " + (Overflows(() => (Int32)checked((UInt32)max)) == w64)
            + " " + (Overflows(() => (Int32)checked((Int64)umax)) == w64) + " " + Overflows(() => (Int32)checked((UInt64)max))
            + " " + Overflows(() => (Int32)checked((UInt64)none)));

        Console.WriteLine("float " + Overflows(() => (Int32)checked((NInt)huge)) + " " + (Overflows(() => (Int32)checked((NInt)d3)) == !w64)
            + " " + Overflows(() => (Int32)checked((NInt)nan)));

        Console.WriteLine("arith " + Overflows(() => (Int32)checked(max + 1)) + " " + Overflows(() => (Int32)checked(umax + 1))
            + " " + Overflows(() => (Int32)checked(zero - 1)) + " " + Overflows(() => (Int32)checked(-min))
            + " " + Overflows(() => (Int32)checked(max * 2)) + " " + Overflows(() => (Int32)checked(A * 3 + 1)));

        NInt[] list = new NInt[] { A - 2, B - 5, A + 1 };
        Console.WriteLine("inlist " + list[0] + " " + list[1] * 1);
    }
}
