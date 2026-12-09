// The language collections, the collection expressions: [1, 2, ..a] is made for the type that the context wants.

/* EXPECT

list 3 1 2 3
spread 5 1 2 3 3 4
array 3 7
hashset 2
empty 0 0
nested 2 2 1
iface 3
ret 2
arg 3
span 3
field 2
d 2 1 2

*/

import System;

using System;
using language csharp; using language collections;
using System.Collections;

class Holder
{
    public List<Int32> Items = [8, 9];
}

class Program
{
    static List<Int32> Make() => [1, 2];

    static List<Int32> Make2()
    {
        return [5, 6];
    }

    static Int32 Count(List<Int32> items) { return items.Count; }

    static Int32 SumSpan(Span<Int32> items)
    {
        Int32 sum = 0;
        for (Int32 i = 0; i < items.Length; i++) sum += items[i];
        return sum;
    }

    static String Join<T>(IEnumerable<T> items)
    {
        String s = "";
        foreach (T item in items)
            s += " " + item;
        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        List<Int32> list = [1, 2, 3];
        Console.WriteLine("list " + list.Count + Join(list));

        Int32[] other = [3, 4];
        List<Int32> spread = [1, 2, ..other, 5];
        List<Int32> sorted = [..list, ..other];
        Console.WriteLine("spread " + sorted.Count + Join(sorted));

        Int32[] array = [4, 5, 7];
        Console.WriteLine("array " + array.Length + " " + array[2]);

        HashSet<Int32> set = [1, 2, 2];
        Console.WriteLine("hashset " + set.Count);

        List<Int32> empty = [];
        Int32[] empty2 = [];
        Console.WriteLine("empty " + empty.Count + " " + empty2.Length);

        List<List<Int32>> nested = [[1, 2], [3]];
        Console.WriteLine("nested " + nested.Count + " " + nested[0].Count + " " + nested[1].Count);

        IEnumerable<Int32> iface = [1, 2, 3];
        Int32 n = 0;
        foreach (Int32 x in iface) n++;
        Console.WriteLine("iface " + n);

        Console.WriteLine("ret " + Make().Count);
        Console.WriteLine("arg " + Count([1, 2, 3]));
        Console.WriteLine("span " + SumSpan([1, 2]));
        Console.WriteLine("field " + new Holder().Items.Count);

        Dictionary<String, Int32> d = ["a": 1, "b": 2];
        Console.WriteLine("d " + d.Count + " " + d["a"] + " " + d["b"]);
    }
}
