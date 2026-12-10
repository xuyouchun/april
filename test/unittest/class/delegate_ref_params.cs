// A delegate type with ref, out and params arguments, and one that returns ref T: Delegate<ref Int32, Int32[]>, Action<ref Int32>.

/* EXPECT

3
7
12
13
14
100
y
5
0
1
6
9
4
2
4
9

*/

import System;

using System;
using language csharp;

class Holder
{
    public Delegate<ref Int32, Int32[]> F;
}

class Program
{
    static ref Int32 Get(Int32[] arr) { return ref arr[0]; }

    static Int32 Sum(params Int32[] xs)
    {
        Int32 s = 0;
        foreach (Int32 x in xs)
            s += x;

        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        // A delegate that returns ref T: the call is a variable.
        Delegate<ref Int32, Int32[]> g = Get;
        Int32[] arr = new Int32[2];
        arr[0] = 3;

        Int32 v = g(arr);
        Console.WriteLine(v);
        g(arr) = 7;
        Console.WriteLine(arr[0]);
        g(arr) += 5;
        Console.WriteLine(arr[0]);
        g(arr)++;
        Console.WriteLine(arr[0]);
        Console.WriteLine(g(arr) + 1);

        Holder h = new Holder();
        h.F = Get;
        h.F(arr) = 100;
        Console.WriteLine(arr[0]);

        // A lambda: => ref x
        Delegate<ref String, String[]> gs = (String[] a) => ref a[1];
        String[] sa = new String[2];
        sa[1] = "x";
        gs(sa) = "y";
        Console.WriteLine(sa[1]);

        // A block lambda: return ref x;
        Delegate<ref Int32, Int32[]> gb = (Int32[] a) => { return ref a[1]; };
        Int32[] arr2 = new Int32[3];
        gb(arr2) = 5;
        Console.WriteLine(arr2[1]);

        // params: no extra argument, one, several, an array.
        Delegate<Int32, params Int32[]> p = Sum;
        Console.WriteLine(p());
        Console.WriteLine(p(1));
        Console.WriteLine(p(1, 2, 3));
        Console.WriteLine(p(new Int32[] { 4, 5 }));

        Func<Int32, params Int32[]> p2 = (params Int32[] xs) => xs.Length;
        Console.WriteLine(p2(7, 8, 9, 10));

        // ref and out through Action / Delegate.
        Action<ref Int32> inc = (ref Int32 x) => { x++; };
        Int32 n = 1;
        inc(ref n);
        Console.WriteLine(n);

        Delegate<Boolean, String, out Int32> tp = (String s, out Int32 o) => { o = s.Length; return true; };
        Int32 len;
        Boolean ok = tp("abcd", out len);
        Console.WriteLine(len);

        // A ref return of a method group, read by a ref local.
        ref Int32 r = ref g(arr);
        r = 9;
        Console.WriteLine(arr[0]);
    }
}
