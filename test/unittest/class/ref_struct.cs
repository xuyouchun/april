// ref struct, readonly ref struct, ref partial struct; ref readonly params, returns and locals; scoped: the modifiers of the newer C# for the values that live on the stack.

/* EXPECT

6
7
5
3
9
12
ok
4

*/

import System;

using System;
using language csharp;

ref struct Window
{
    public Int32 Start;
    public Int32 Length;

    public Window(Int32 start, Int32 length) { Start = start; Length = length; }

    public Int32 End() { return Start + Length; }
}

readonly ref struct Pair
{
    public readonly Int32 A;
    public readonly Int32 B;

    public Pair(Int32 a, Int32 b) { A = a; B = b; }

    public Int32 Sum() { return A + B; }
}

public ref partial struct Counter
{
    public Int32 N;
}

class Program
{
    static Int32 Read(ref readonly Int32 x) { return x; }

    static Int32 Twice(scoped ref Int32 x) { x *= 2; return x; }

    static Int32 Total(scoped Window w) { return w.End(); }

    static Int32 __slot = 9;

    static ref readonly Int32 Slot() { return ref __slot; }

    [EntryPoint]
    public static void Main()
    {
        var w = new Window(2, 4);
        Console.WriteLine(w.End());
        Console.WriteLine(Total(new Window(3, 4)));

        var p = new Pair(2, 3);
        Console.WriteLine(p.Sum());

        var c = new Counter();
        c.N = 3;
        Console.WriteLine(c.N);

        Console.WriteLine(Slot());

        Int32 v = 6;
        Console.WriteLine(Twice(ref v));

        scoped Window local = new Window(0, 1);
        Console.WriteLine(local.End() == 1? "ok" : "no");

        ref readonly Int32 r = ref v;
        Console.WriteLine(Read(r) / 3);
    }
}
