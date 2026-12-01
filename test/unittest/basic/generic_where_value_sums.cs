// The proof of the conditions on the values knows the sums (linear conditions of many params) and the ranges of what is not linear
// (products, remainders, bit operations).

/* EXPECT

ok
3 7 12

*/

import System;

using System;

public struct Sum<Int32 A, Int32 B> where A + B <= 100 { public Int32 V { get { return A + B; } } }
public struct Small<Int32 N> where N >= 0 and N <= 100 { public Int32 V { get { return N; } } }
public struct Big<Int32 N> where N >= 10 { }

// A + B <= 100 is told by the sum of their ranges, or by the sum itself.
public struct Use1<Int32 A, Int32 B> where A >= 0 and A <= 40 and B >= 0 and B <= 50 { public Sum<A, B> S; }
public struct Use2<Int32 A, Int32 B> where A + B <= 60 { public Sum<A, B> S; }
public struct Use3<Int32 A, Int32 B> where A + B <= 60 and B >= 0 and A >= 10 { public Big<A> L; }

// 2 * A + 1 <= B, B <= 50: A <= 24.
public struct Chain<Int32 A, Int32 B> where 2 * A + 1 <= B and B <= 50 and A >= 0 { public Small<A> S; public Small<B> T; }

// A sum of three, with the weights.
public struct Three<Int32 A, Int32 B, Int32 C> where A >= 1 and B >= 1 and C >= 1 and A + B + C <= 10 { public Sum<A, B> S; public Small<C> T; }

// The ranges of the products, the remainders and the bit operations.
public struct Prod<Int32 N, Int32 M> where N * M <= 100 { }
public struct Rem<Int32 N> where N % 8 >= 0 and (N & 7) <= 7 { }
public struct UseProd<Int32 A, Int32 B> where A >= 0 and A <= 10 and B >= 0 and B <= 10 { public Prod<A, B> P; }
public struct UseRem<Int32 N> where N >= 0 { public Rem<N> R; }

public class Program
{
    [EntryPoint]
    public static void Main()
    {
        Use1<10, 20> u1; Use2<20, 30> u2; Use3<15, 6> u3; Chain<3, 10> c; Three<1, 2, 3> t; UseProd<5, 7> p; UseRem<100> r;
        Console.WriteLine("ok");

        Sum<1, 2> s1; Sum<3, 4> s2; Sum<5, 7> s3;
        Console.WriteLine(s1.V + " " + s2.V + " " + s3.V);
    }
}
