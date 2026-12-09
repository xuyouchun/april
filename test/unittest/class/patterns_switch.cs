// The language patterns, the switch expression: value switch { pattern => result, pattern when condition => result, _ => result }.

/* EXPECT

zero
small 3
big 30
neg
text hi
other
a is 1
1
two or three
21
ok
caught

*/

import System;

using System;
using language csharp; using language patterns;

class Item
{
    public Int32 Size;
    public Item(Int32 size) { Size = size; }
}

class Program
{
    static String Kind(Int32 v)
    {
        return v switch
        {
            0 => "zero",
            < 0 => "neg",
            > 0 and < 10 => "small " + v,
            _ => "big " + v,
        };
    }

    static String Type(Object o)
    {
        return o switch
        {
            String s when s.Length > 0 => "text " + s,
            Int32 n => "int " + n,
            null => "null",
            _ => "other",
        };
    }

    static Int32 calls = 0;
    static Int32 Next() { calls++; return 1; }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Kind(0));
        Console.WriteLine(Kind(3));
        Console.WriteLine(Kind(30));
        Console.WriteLine(Kind(-4));

        Console.WriteLine(Type("hi"));
        Console.WriteLine(Type(1.5));

        // The value is evaluated once, a variable of a pattern is in its result.
        String text = Next() switch { 1 => "a is 1", _ => "?" };
        Console.WriteLine(text);
        Console.WriteLine(calls);

        Int32 x = 3;
        Console.WriteLine(x switch { 2 or 3 => "two or three", _ => "none" });

        // A switch expression is an operand: x * (y switch { ... }).
        Int32 y = 2;
        Console.WriteLine(10 + y switch { 2 => 11, _ => 0 });

        Item item = new Item(5);
        Console.WriteLine(item switch { { Size: > 3 } => "ok", _ => "no" });

        // No arm has the value.
        try
        {
            String r = x switch { 1 => "one", 2 => "two" };
            Console.WriteLine(r);
        }
        catch (InvalidOperationException e)
        {
            Console.WriteLine("caught");
        }
    }
}
