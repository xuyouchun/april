// A named condition on the values of generic params: `where Rules.Small<N>` is the where clause of the method Small<Int32 N>() of Rules, used by a type, by
// a type that proves it for its own params, and by two at once. The library has one for the lengths of inline arrays: Constraints.InlineArrayLength.

/* EXPECT

50
7
7

*/

import System;

using System;

static class Rules
{
    public static Void Small<Int32 N>() where N >= 0 && N <= 100 { }
    public static Void Ordered<Int32 A, Int32 B>() where A <= B { }
}

struct Buf<T, Int32 N> where Rules.Small<N>
{
    public T Item;
    public Int32 Count { get { return N; } }
}

struct Pair<Int32 A, Int32 B> where Rules.Ordered<A, B> && Rules.Small<B>
{
    public Int32 Span { get { return B - A; } }
}

class Wrap<Int32 K> where Rules.Small<K>
{
    public Buf<Int32, K> B;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Buf<Int32, 50> b = new Buf<Int32, 50>();
        Console.WriteLine(b.Count);
        Pair<2, 9> p = new Pair<2, 9>();
        Console.WriteLine(p.Span);
        Wrap<7> w = new Wrap<7>();
        Console.WriteLine(w.B.Count);
    }
}
