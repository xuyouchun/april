// foreach over a String, Enum.GetValues / GetNames / HasFlag, Exception.StackTrace, ValueTuple, IntPtr, the IEnumerable that is
// not generic, ImmutableList, PLINQ (AsParallel), and a query that is enumerated twice.

/* EXPECT

a
b
Red
Green
Blue
3
Green
True
False
True
True
(1, a)
True
1
2
7
8
0
3
9
1
3
20
5
True
Ann!
Bob!
Ann!
Bob!

*/

import System;

using System;
using System.Collections;
using System.Linq;
using language csharp;

enum Color { Red, Green, Blue }

[Flags]
enum Mode { A = 1, B = 2, C = 4 }

class Program
{
    static void Show(IEnumerable items)
    {
        foreach (var x in items)
            Console.WriteLine(x);
    }

    [EntryPoint]
    public static void Main()
    {
        foreach (Char ch in "ab")
            Console.WriteLine(ch);

        foreach (var c in Enum.GetValues(typeof(Color)))
            Console.WriteLine(c);

        Color[] colors = Enum.GetValues<Color>();
        Console.WriteLine(colors.Length);
        Console.WriteLine(Enum.GetNames(typeof(Color))[1]);

        Mode m = Mode.A | Mode.B;
        Console.WriteLine(m.HasFlag(Mode.A));
        Console.WriteLine(m.HasFlag(Mode.C));
        Console.WriteLine(m.HasFlag(Mode.A | Mode.B));

        try { throw new Exception("x"); }
        catch (Exception e) { Console.WriteLine(e.StackTrace != null); }

        ValueTuple<Int32, String> v = new ValueTuple<Int32, String>(1, "a");
        Console.WriteLine(v);

        IntPtr p = IntPtr.Zero;
        Console.WriteLine(p == IntPtr.Zero);

        List<Int32> list = new List<Int32> { 1, 2 };
        Show(list);
        Show(new Int32[] { 7, 8 });

        ImmutableList<Int32> il = ImmutableList<Int32>.Empty.Add(1).Add(2).Add(3);
        Console.WriteLine(ImmutableList<Int32>.Empty.Count);
        Console.WriteLine(il.Count);
        foreach (var x in il.Remove(2).Insert(0, 9))
            Console.WriteLine(x);

        foreach (var x in list.AsParallel().Select(i => i * 10).Where(i => i > 10))
            Console.WriteLine(x);

        Console.WriteLine(list.AsParallel().Select(i => i + 1).Sum());
        Console.WriteLine(list.AsParallel().Any(i => i > 1));

        List<String> names = new List<String> { "Ann", "Bob" };
        var q = names.Select(n => n + "!");
        foreach (var s in q) Console.WriteLine(s);
        foreach (var s in q) Console.WriteLine(s);
    }
}
