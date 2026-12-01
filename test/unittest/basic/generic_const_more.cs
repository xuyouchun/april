// Generic params that are constants, more: the argument is a name of a constant (a const of the type, of the method, of another type, an item of an enum)
// or an expression in parentheses; an enum is the type of a param; the length of an inline array is a param (Int32 data[N], Int32[N]), and it is
// inferred from the argument of a call.

/* EXPECT

8 7 3 6
Green 2
Paint<Color(1)>
True
6 6 9
5 10 4

*/

import System;

using System;
using System.Utilities;

public enum Color { Red = 1, Green = 2 }

public class Config
{
    public const Int32 Limit = 8;
}

public struct Buf<T, Int32 N>
{
    public Int32 Cap { get { return N; } }
}

public class Paint<Color C>
{
    public Color Get() { return C; }
    public Int32 Number() { return (Int32)C; }
}

public struct Ring<T, Int32 N> where N >= 0 and N <= 1048576
{
    public T Items[N];
    public Int32 Capacity { get { return N; } }
    public Int32 Count() { return Items.Length; }
}

public class Util
{
    public static Int32 Len<Int32 N>(Int32[N] a) where N >= 0 and N <= 1048576 { return N; }
    public static Int32 Total<T, Int32 N>(InlineArray<T, N> a) where N >= 0 and N <= 1048576 { return a.Length * 2; }
}

public class Program
{
    const Int32 Local = 3;

    [EntryPoint]
    public static void Main()
    {
        Buf<Int32, Config.Limit> a;
        Buf<Int32, (2 + 5)> b;
        Buf<Int32, Local> c;
        const Int32 Inside = 6;
        Buf<Int32, Inside> d;
        Console.WriteLine(a.Cap + " " + b.Cap + " " + c.Cap + " " + d.Cap);

        Paint<Color.Green> p = new Paint<Color.Green>();
        Console.WriteLine(p.Get() + " " + p.Number());
        Console.WriteLine(typeof(Paint<Color.Red>).Name);
        Console.WriteLine(typeof(Buf<Int32, Config.Limit>) == typeof(Buf<Int32, 8>));

        Ring<Int32, 6> r;
        r.Items[5] = 9;
        Console.WriteLine(r.Capacity + " " + r.Count() + " " + r.Items[5]);

        Int32 x[5];
        Console.WriteLine(Util.Len(x) + " " + Util.Total(x) + " " + Util.Len<4>(default(Int32[4])));
    }
}
