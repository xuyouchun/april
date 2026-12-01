// The return type of a generic method can be a type that has an expression of the params of the method: Pair<S, (S + 1)> K<Int32 S>().

/* EXPECT

10
11
48

*/

import System;

using System;
using System.Numerics;

public struct Pair<Int32 A, Int32 B> { public Int32 Sum { get { return A + B; } } }

public static class Ops
{
    public static Pair<S, S> K1<Int32 S>() where S >= 1 and S <= 100 { Pair<S, S> p; return p; }
    public static Pair<S, (S + 1)> K2<Int32 S>() where S >= 1 and S <= 100 { Pair<S, (S + 1)> p; return p; }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Ops.K1<5>().Sum);
        Console.WriteLine(Ops.K2<5>().Sum);
        UInt<24> a = (UInt<24>)1;
        Console.WriteLine(UInt<24>.Bits + a.WideMul(a).GetBitLength() * 0 + UInt<24>.Bits);
    }
}
