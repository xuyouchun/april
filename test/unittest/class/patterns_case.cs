// The language patterns, the labels of a switch statement: case > 5: , case 1 or 2: , case { Size: 3 }: , case String s and not null: , with a condition.

/* EXPECT

neg
small
1 or 2
big
text hi
size 3
other
7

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
    static String Number(Int32 v)
    {
        switch (v)
        {
            case < 0:
                return "neg";
            case 1 or 2:
                return "1 or 2";
            case > 2 and < 10:
                return "small";
            default:
                return "big";
        }
    }

    static String Thing(Object o)
    {
        switch (o)
        {
            case String s and not null when s.Length > 1:
                return "text " + s;
            case Item { Size: 3 }:
                return "size 3";
            case Int32 n and > 5:
                return "n " + n;
            default:
                return "other";
        }
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Number(-1));
        Console.WriteLine(Number(5));
        Console.WriteLine(Number(2));
        Console.WriteLine(Number(50));

        Console.WriteLine(Thing("hi"));
        Console.WriteLine(Thing(new Item(3)));
        Console.WriteLine(Thing(new Item(4)));
        Console.WriteLine(Thing(7).Substring(2));
    }
}
