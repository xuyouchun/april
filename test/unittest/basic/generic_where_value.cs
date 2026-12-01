// Conditions on the values of the generic params that are constants: where N >= 0 and N <= 100, where N % 2 == 0, where M != 0 and N % M == 0, not,
// and/or (as && and ||). The arguments that are params of the declaration that has the instance are proved with its conditions.

/* EXPECT

100 8 3 5
ok
2 4

*/

import System;

using System;

public struct Buf<T, Int32 N> where N >= 0 and N <= 100
{
    public Int32 Cap { get { return N; } }
}

public struct Even<Int32 N> where N % 2 == 0 && N > 0 { public Int32 V { get { return N; } } }

public struct Div<Int32 N, Int32 M> where M != 0 and N % M == 0 and not (N < 0) { public Int32 Q { get { return N / M; } } }

public struct Le<Int32 A, Int32 B> where A <= B { }

// The conditions of the declaration tell the conditions of the instances that it has.
public struct Ok1<Int32 N> where N >= 0 and N <= 100 { public Buf<Int32, N> S; }
public struct Ok2<Int32 N> where N >= 10 && N <= 50 { public Buf<Int32, N> S; }
public struct Ok3<Int32 N> where N % 4 == 0 and N > 0 { public Even<N> E; }
public struct Ok4<Int32 A, Int32 B, Int32 C> where A <= B and B <= C { public Le<A, C> L; public Le<A, B> M; }
public struct Ok5<Int32 A, Int32 B> where A < B { public Le<A, B> L; }
public struct Ok6<Int32 N> where N == 3 or N == 5 { public Buf<Int32, N> S; }

public class Util
{
    public static Int32 Half<Int32 N>() where N % 2 == 0 { return N / 2; }
    public static Int32 Double<Int32 N>() where N % 2 == 0 { return Half<N>() * 4; }
}

public class Program
{
    [EntryPoint]
    public static void Main()
    {
        Buf<Int32, 100> a;
        Even<8> e;
        Div<12, 4> d;
        Console.WriteLine(a.Cap + " " + e.V + " " + d.Q + " " + Util.Half<10>());

        Ok1<5> o1; Ok2<20> o2; Ok3<8> o3; Ok4<1, 2, 3> o4; Ok5<1, 2> o5; Ok6<5> o6;
        Console.WriteLine("ok");

        Console.WriteLine(Util.Half<4>() + " " + Util.Double<2>());
    }
}
