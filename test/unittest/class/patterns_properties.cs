// The language patterns, property patterns: { A: p, B.C: q }, with a type before the braces and a name after them, a pattern of a member that is a pattern, `_`.

/* EXPECT

1
True
False
big
small
none
True
False
True
7
True
False
True

*/

import System;

using System;
using language csharp; using language patterns;

class Inner
{
    public Int32 N;
    public Inner(Int32 n) { N = n; }
}

class Item
{
    public String Name;
    public Int32 Size;
    public Inner Inside;

    public Item(String name, Int32 size, Inner inside) { Name = name; Size = size; Inside = inside; }
}

class Program
{
    static String Describe(Item item)
    {
        if (item is { Size: > 10 }) return "big";
        if (item is { Size: >= 1 and <= 10 }) return "small";
        return "none";
    }

    [EntryPoint]
    public static void Main()
    {
        Item a = new Item("a", 20, new Inner(7)), b = new Item("b", 5, null), c = null;

        // A property that is a constant.
        Console.WriteLine(b.Name is "b" ? 1 : 0);

        // { } is not null.
        Console.WriteLine(a is { });
        Console.WriteLine(c is { });

        Console.WriteLine(Describe(a));
        Console.WriteLine(Describe(b));
        Console.WriteLine(Describe(c));

        // The type before the braces, the extended member path, the not null of a member.
        Object o = a;
        Console.WriteLine(o is Item { Name: "a", Inside.N: 7 });
        Console.WriteLine(o is Item { Name: "z" });
        Console.WriteLine(b is { Inside: null });

        // The name after the braces is a variable, the pattern after `var` and `_` too.
        if (o is Item { Size: var size } item and { Inside: { N: var n } })
            Console.WriteLine(n);
        else
            Console.WriteLine("no");

        Console.WriteLine(a is { Name: _, Size: 20 });
        Console.WriteLine(a is { Name: "q" } or { Size: 21 });
        Console.WriteLine(a is not { Size: 1 });
    }
}
