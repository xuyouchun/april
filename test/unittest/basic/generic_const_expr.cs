// The arguments of generic params that are constants can be expressions of the params of the declaration: Pair<N, (N + 1)>. The expression is in a
// canonical form: (N + 1), (1 + N) and (N + 2 - 1) are one type, (N + 1 - 1) is N.

/* EXPECT

3 4
3 4
7 8
2 2
10 20
True
4 5
3 4
5 6

*/

import System;

using System;

public struct Pair<Int32 A, Int32 B>
{
    public Int32 First { get { return A; } }
    public Int32 Second { get { return B; } }
}

public struct Next<Int32 N> where N >= 0 and N <= 1000
{
    public Pair<N, (N + 1)> P;
    public Pair<N, (1 + N)> Q;
    public Pair<N, (N + 2 - 1)> R;
}

public struct Twice<Int32 N> where N >= 0 and N <= 1000
{
    public Pair<(N * 2), (2 * N + 0)> P;
    public Pair<(N - N + 1), (N + 1 - 1)> Q;
}

public struct Half<Int32 N> where N >= 0 and N <= 1000 { public Pair<(N / 2), ((N + 1) / 2)> P; }

// An expression in the argument of another: (N + 1) + 1 is N + 2.
public struct Mid<Int32 M> where M >= 0 and M <= 1000 { public Pair<M, (M + 1)> P; }
public struct Top<Int32 N> where N >= 0 and N <= 100 { public Mid<(N + 1)> M; public Mid<(N + 2 - 1)> M2; }

public class Program
{
    [EntryPoint]
    public static void Main()
    {
        Next<3> n;
        Console.WriteLine(n.P.First + " " + n.P.Second);
        Console.WriteLine(n.Q.First + " " + n.R.Second);

        Pair<7, 8> p78 = n.P.First == 3? new Pair<7, 8>() : new Pair<7, 8>();
        Console.WriteLine(p78.First + " " + p78.Second);

        Twice<1> t;
        Console.WriteLine(t.P.First + " " + t.P.Second);

        Twice<10> t10;
        Console.WriteLine(t10.Q.First + 9 + " " + t10.P.First);

        // The same type: one is assigned to the other.
        n.P = n.Q;
        n.R = n.P;
        Console.WriteLine(n.R.Second == 4);

        Top<3> top;
        Console.WriteLine(top.M.P.First + " " + top.M2.P.Second);

        Half<7> half;
        Console.WriteLine(half.P.First + " " + half.P.Second);

        top.M = top.M2;
        Console.WriteLine(top.M.P.Second + " " + (top.M.P.Second + 1));
    }
}
