// IReadOnlySet (HashSet, SortedSet), the set operations of SortedSet, ReadOnlyCollection (List.AsReadOnly), ReadOnlyDictionary and ImmutableArray.
// `return this;` in a generic class (Box<T> Me()) is the same.

/* EXPECT

set True False 3 True False
sorted 1 3 5 True True
symmetric 1 2 5 6 True True True
view 3 30 True 2 60 10 20 30
copyto 0 10 20 30 0
dict 2 2 True False 2 2
immutable 1 2 3 | 0 1 3 4 | 1 9 3 | 1 2 3 7 8 | 1 3 True
members 3 3 False 3 2 False True 6
copy 4 5 2 1 2 3
range True
this 7 7 0

*/

import System;

using System;
using System.Collections;
using System.Linq;

class Box<T>
{
    public T V;

    public Box<T> Me() { return this; }

    public Box<T> Pick(Boolean own) { if (own) return this; return new Box<T>(); }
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

    static Boolean Has(IReadOnlySet<Int32> set, Int32 value) { return set.Contains(value); }

    static Int32 Total(IReadOnlyList<Int32> list)
    {
        Int32 t = 0;
        for (Int32 i = 0; i < list.Count; i++)
            t += list[i];

        return t;
    }

    [EntryPoint]
    public static void Main()
    {
        // The sets as a read only interface.
        HashSet<Int32> hs = new HashSet<Int32>();
        hs.Add(1); hs.Add(2); hs.Add(3);
        SortedSet<Int32> ss = new SortedSet<Int32>();
        ss.Add(5); ss.Add(1); ss.Add(3);
        IReadOnlySet<Int32> rs = hs;
        Console.WriteLine("set " + Has(hs, 2) + " " + Has(ss, 4) + " " + rs.Count + " " + rs.IsSubsetOf(new Int32[] { 1, 2, 3, 4 }) + " " + rs.Overlaps(new Int32[] { 9 }));
        IReadOnlySet<Int32> rs2 = ss;
        Console.WriteLine("sorted " + J(ss) + " " + rs2.IsSupersetOf(new Int32[] { 1, 5 }) + " " + rs2.SetEquals(new Int32[] { 3, 1, 5, 5 }));

        SortedSet<Int32> a = new SortedSet<Int32>(new Int32[] { 1, 2, 3, 4 });
        a.SymmetricExceptWith(new Int32[] { 3, 4, 5, 6 });
        Console.WriteLine("symmetric " + J(a) + " " + a.IsSubsetOf(new Int32[] { 1, 2, 5, 6, 7 }) + " " + a.Overlaps(new Int32[] { 6 }) + " " + a.SetEquals(new Int32[] { 1, 2, 5, 6 }));

        // ReadOnlyCollection: a view of a list.
        List<Int32> list = new List<Int32>();
        list.Add(10); list.Add(20);
        ReadOnlyCollection<Int32> view = list.AsReadOnly();
        list.Add(30);
        Console.WriteLine("view " + view.Count + " " + view[2] + " " + view.Contains(20) + " " + view.IndexOf(30) + " " + Total(view) + " " + J(view));
        Int32[] copy = new Int32[5];
        view.CopyTo(copy, 1);
        Console.WriteLine("copyto " + J(copy));

        // ReadOnlyDictionary.
        Dictionary<String, Int32> dict = new Dictionary<String, Int32>();
        dict.Add("a", 1);
        ReadOnlyDictionary<String, Int32> rd = new ReadOnlyDictionary<String, Int32>(dict);
        dict.Add("b", 2);
        Int32 got;
        Console.WriteLine("dict " + rd.Count + " " + rd["b"] + " " + rd.ContainsKey("a") + " " + rd.TryGetValue("c", out got) + " " + rd.Keys.Count + " " + rd.Values.Count);

        // ImmutableArray: the changes give another array.
        ImmutableArray<Int32> arr = ImmutableArray<Int32>.Create(new Int32[] { 1, 2, 3 });
        ImmutableArray<Int32> arr2 = arr.Add(4).Insert(0, 0).RemoveAt(2);
        Console.WriteLine("immutable " + J(arr) + " | " + J(arr2) + " | " + J(arr.SetItem(1, 9)) + " | " + J(arr.AddRange(new Int32[] { 7, 8 })) + " | " + J(arr.Remove(2)) + " " + (arr.Remove(99) == arr));
        Console.WriteLine("members " + arr.Length + " " + arr.Count + " " + arr.IsEmpty + " " + arr[2] + " " + arr.IndexOf(3) + " " + arr.Contains(5) + " " + ImmutableArray<Int32>.Empty.IsEmpty + " " + Total(arr));
        Int32[] source = new Int32[] { 4, 5 };
        ImmutableArray<Int32> frozen = ImmutableArray<Int32>.Create(source);
        source[0] = 99;
        Int32[] back = frozen.ToArray();
        back[1] = 77;
        Console.WriteLine("copy " + J(frozen) + " " + frozen.AsSpan().Length + " " + J(ImmutableArray<Int32>.CreateRange(hs)));

        Boolean threw = false;
        try { arr.RemoveAt(3); } catch (OutOfRangeException) { threw = true; }
        Console.WriteLine("range " + threw);

        Box<Int32> box = new Box<Int32>();
        box.V = 7;
        Console.WriteLine("this " + box.Me().V + " " + box.Pick(true).V + " " + box.Pick(false).V);
    }
}
