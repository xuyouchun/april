// System.Linq: Append, Prepend, TakeLast, SkipLast, Chunk, DistinctBy, UnionBy, IntersectBy, ExceptBy, MinBy, MaxBy, CountBy, Order,
// OrderDescending and ToHashSet (the methods that have not a comparer use the default one of the type).

/* EXPECT

append 5 3 8 1 9 3 7 | prepend 0 5 3 8 1 9 3
takelast 9 3 | 5 3 8 1 9 3 | []
skiplast 5 3 8 1 | [] | 5 3 8 1 9 3
chunk 2 5 3 8 1 | 9 3 | 1 1
distinctby ann bob di
unionby ann bob di
intersectby bob di
exceptby bob di
minby bob maxby di first-of-ties ann
minby-str ann ed
countby 30:2 25:2 41:1
order 1 3 3 5 8 9 | 9 8 5 3 3 1
order-str a b c
tohashset 5 True False
lazy 0
then 9 3 6
chunk-zero True
maxby-empty True

*/

import System;

using System;
using System.Collections;
using System.Linq;

class Person
{
    public Person(String name, Int32 age) { Name = name; Age = age; }

    public String Name;
    public Int32 Age;
}

class Program
{
    static String J<T>(IEnumerable<T> items)
    {
        String s = "";
        foreach (T item in items)
            s += (s.Length > 0 ? " " : "") + item;

        return s;
    }

    static Int32 Calls = 0;

    static Int32 Counted(Int32 x) { Calls++; return x; }

    [EntryPoint]
    public static void Main()
    {
        Int32[] a = new Int32[] { 5, 3, 8, 1, 9, 3 };

        Console.WriteLine("append " + J(a.Append(7)) + " | prepend " + J(a.Prepend(0)));
        Console.WriteLine("takelast " + J(a.TakeLast(2)) + " | " + J(a.TakeLast(10)) + " | [" + J(a.TakeLast(0)) + "]");
        Console.WriteLine("skiplast " + J(a.SkipLast(2)) + " | [" + J(a.SkipLast(10)) + "] | " + J(a.SkipLast(0)));

        Int32[][] chunks = a.Chunk(4).ToArray();
        Console.WriteLine("chunk " + chunks.Length + " " + J(chunks[0]) + " | " + J(chunks[1]) + " | " + a.Chunk(6).Count() + " " + a.Chunk(100).Count());

        Person[] people = new Person[] { new Person("ann", 30), new Person("bob", 25), new Person("cy", 30), new Person("di", 41), new Person("ed", 25) };

        Console.WriteLine("distinctby " + J(people.DistinctBy(p => p.Age).Select(p => p.Name)));
        Console.WriteLine("unionby " + J(people.Take(2).UnionBy(people.Skip(2), p => p.Age).Select(p => p.Name)));
        Console.WriteLine("intersectby " + J(people.IntersectBy(new Int32[] { 41, 25, 25, 7 }, p => p.Age).Select(p => p.Name)));
        Console.WriteLine("exceptby " + J(people.ExceptBy(new Int32[] { 30 }, p => p.Age).Select(p => p.Name)));

        Console.WriteLine("minby " + people.MinBy(p => p.Age).Name + " maxby " + people.MaxBy(p => p.Age).Name + " first-of-ties " + people.MaxBy(p => p.Age / 10 * 0).Name);
        Console.WriteLine("minby-str " + people.MinBy(p => p.Name).Name + " " + people.MaxBy(p => p.Name).Name);

        IEnumerable<KeyValuePair<Int32, Int32>> counts = people.CountBy(p => p.Age);
        String c = "";
        foreach (KeyValuePair<Int32, Int32> pair in counts)
            c += pair.Key + ":" + pair.Value + " ";
        Console.WriteLine("countby " + c.Trim());

        Console.WriteLine("order " + J(a.Order()) + " | " + J(a.OrderDescending()));
        Console.WriteLine("order-str " + J(new String[] { "b", "c", "a" }.Order()));

        HashSet<Int32> set = a.ToHashSet();
        Console.WriteLine("tohashset " + set.Count + " " + set.Contains(8) + " " + set.Contains(2));

        // Deferred: nothing is asked before the items are.
        IEnumerable<Int32> lazy = a.Select(x => Counted(x)).TakeLast(2);
        Console.WriteLine("lazy " + Calls);
        Console.WriteLine("then " + J(lazy) + " " + Calls);

        Boolean threw = false;
        try { a.Chunk(0).Count(); } catch (OutOfRangeException) { threw = true; }
        Console.WriteLine("chunk-zero " + threw);

        threw = false;
        try { new Int32[0].MaxBy(x => x); } catch (InvalidOperationException) { threw = true; }
        Console.WriteLine("maxby-empty " + threw);
    }
}
