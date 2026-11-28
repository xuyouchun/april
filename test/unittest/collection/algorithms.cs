// The algorithms of the collections (Collections.Algorithms), that work on the span of an array, a list, or a part of them:
// the sorts (the order of the type, a comparison, a comparer that is a struct), the stable one, the partial one, the n-th element,
// the searches in a sorted span, the heap, the order of the items (reverse, rotate, shuffle, the permutations), the searches,
// the removals and the partitions. The lists and the arrays have them as members.

/* EXPECT

sort 1 2 3 5 8 9
sort desc 9 8 5 3 2 1
sort struct 9 8 5 3 2 1
sort big True True
sort strings ant bee cat dog eel
sort part 4 1 2 3 9 5 0
stable 1a 1b 1c 2a 2b 3a 3b
issorted True False
partial 1 2 3
nth 4 True
bounds 1 4 4 True -5 -7 -1
heap True 9 9 8 5 3 2 1
heap push 8 True
minmax 2 3 -1
reverse 5 4 3 2 1
rotate 3 4 5 1 2 | 4 5 1 2 3
shuffle True True
perm 120 True
index 2 3 -1 True 2 3
remove 3 1 2 4 | 3 3 3
unique 4 1 2 3 4
partition 3 True
stable partition 2 4 6 1 3 5 | 3
equal True False 2 0 -1
list 1 2 3 5 8 | 2 -4 | 2
list more 3 2 1 7 7 | 5 7
array 1 2 3 | 2
random True True True

*/

import System;

using System;
using System.Collections;

struct ByKey : IComparer<Pair>
{
    public Int32 Compare(Pair x, Pair y) => x.Key.CompareTo(y.Key);
}

struct Pair
{
    public Pair(Int32 key, String tag)
    {
        Key = key;
        Tag = tag;
    }

    public Int32 Key;
    public String Tag;
}

struct Descending : IComparer<Int32>
{
    public Int32 Compare(Int32 x, Int32 y) => y.CompareTo(x);
}

class Program
{
    static String Show(Span<Int32> s)
    {
        String r = "";
        for (Int32 k = 0; k < s.Length; k++)
            r += (k == 0? "" : " ") + s[k];

        return r;
    }

    [EntryPoint]
    public static void Main()
    {
        Int32[] a = new Int32[] { 5, 2, 9, 1, 8, 3 };
        Algorithms.Sort<Int32>(a);
        Console.WriteLine("sort " + Show(a));

        a = new Int32[] { 5, 2, 9, 1, 8, 3 };
        Algorithms.Sort<Int32>(a, (x, y) => y - x);
        Console.WriteLine("sort desc " + Show(a));

        a = new Int32[] { 5, 2, 9, 1, 8, 3 };
        Algorithms.Sort<Int32, Descending>(a, new Descending());
        Console.WriteLine("sort struct " + Show(a));

        // A big array: sorted, and the same items (the sum).
        Random random = new Random(12345);
        Int32[] big = new Int32[5000];
        Int64 sum = 0;
        for (Int32 k = 0; k < big.Length; k++)
        {
            big[k] = random.Next(1000);
            sum += big[k];
        }

        Algorithms.Sort<Int32>(big);
        Int64 sum2 = 0;
        for (Int32 k = 0; k < big.Length; k++)
            sum2 += big[k];

        Console.WriteLine("sort big " + Algorithms.IsSorted<Int32>(big) + " " + (sum == sum2));

        String[] words = new String[] { "dog", "bee", "eel", "ant", "cat" };
        Algorithms.Sort<String>(words);
        Console.WriteLine("sort strings " + words[0] + " " + words[1] + " " + words[2] + " " + words[3] + " " + words[4]);

        // A part of an array.
        a = new Int32[] { 4, 9, 3, 2, 1, 5, 0 };
        Algorithms.Sort<Int32>(new Span<Int32>(a, 1, 4));
        Console.WriteLine("sort part " + Show(a));

        // Stable: the items with the same key stay in their order.
        Pair[] pairs = new Pair[] { new Pair(2, "a"), new Pair(1, "a"), new Pair(3, "a"), new Pair(1, "b"), new Pair(2, "b"),
                                    new Pair(3, "b"), new Pair(1, "c") };
        Algorithms.StableSort<Pair, ByKey>(new Span<Pair>(pairs), new ByKey());
        String st = "";
        for (Int32 k = 0; k < pairs.Length; k++)
            st += (k == 0? "" : " ") + pairs[k].Key + pairs[k].Tag;

        Console.WriteLine("stable " + st);

        Console.WriteLine("issorted " + Algorithms.IsSorted<Int32>(new Int32[] { 1, 2, 2, 5 }) + " "
                                     + Algorithms.IsSorted<Int32>(new Int32[] { 1, 3, 2 }));

        a = new Int32[] { 9, 3, 7, 1, 8, 2, 6 };
        Algorithms.PartialSort<Int32>(a, 3);
        Console.WriteLine("partial " + a[0] + " " + a[1] + " " + a[2]);

        // The n-th element is the one of the sorted array: the others are before or after it.
        a = new Int32[] { 9, 3, 7, 1, 8, 2, 6, 4, 5, 0, 12, 11, 10, 15, 14, 13, 19, 18, 17, 16 };
        Algorithms.NthElement<Int32>(a, 4);
        Boolean ok = true;
        for (Int32 k = 0; k < 4; k++)
            ok = ok && a[k] <= a[4];

        for (Int32 k = 5; k < a.Length; k++)
            ok = ok && a[k] >= a[4];

        Console.WriteLine("nth " + a[4] + " " + ok);

        // Search in a sorted span.
        a = new Int32[] { 1, 3, 3, 3, 7, 9 };
        Console.WriteLine("bounds " + Algorithms.LowerBound<Int32>(a, 3) + " " + Algorithms.UpperBound<Int32>(a, 3) + " "
                                     + Algorithms.BinarySearch<Int32>(a, 7) + " "
                                     + (Algorithms.BinarySearch<Int32>(a, 3) >= 1) + " " + Algorithms.BinarySearch<Int32>(a, 4) + " "
                                     + Algorithms.BinarySearch<Int32>(a, 100) + " " + Algorithms.BinarySearch<Int32>(a, 0));

        // The heap.
        a = new Int32[] { 3, 9, 2, 8, 5, 1 };
        Algorithms.MakeHeap<Int32>(a);
        Boolean heap = Algorithms.IsHeap<Int32>(a);
        Int32 top = a[0];
        Algorithms.SortHeap<Int32>(a);
        // Sorted from the largest of the heap: the order is the one of the comparer, so the items are increasing.
        Console.WriteLine("heap " + heap + " " + top + " " + Show(new Int32[] { a[5], a[4], a[3], a[2], a[1], a[0] }));

        Int32[] h = new Int32[] { 8, 5, 3, 1, 7 };
        Algorithms.MakeHeap<Int32>(new Span<Int32>(h, 0, 4));
        Algorithms.PushHeap<Int32>(h);
        Console.WriteLine("heap push " + h[0] + " " + Algorithms.IsHeap<Int32>(h));

        a = new Int32[] { 5, 3, 1, 9, 1 };
        Console.WriteLine("minmax " + Algorithms.MinIndex<Int32>(a) + " " + Algorithms.MaxIndex<Int32>(a)
                                      + " " + Algorithms.MinIndex<Int32>(new Int32[0]));

        // The order of the items.
        a = new Int32[] { 1, 2, 3, 4, 5 };
        Algorithms.Reverse<Int32>(a);
        Console.WriteLine("reverse " + Show(a));

        a = new Int32[] { 1, 2, 3, 4, 5 };
        Algorithms.Rotate<Int32>(a, 2);
        String r1 = Show(a);
        Algorithms.Rotate<Int32>(a, -4);
        Console.WriteLine("rotate " + r1 + " | " + Show(a));

        a = new Int32[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        Algorithms.Shuffle<Int32>(a, new Random(7));
        Boolean moved = false;
        for (Int32 k = 0; k < a.Length; k++)
            moved = moved || a[k] != k + 1;

        Algorithms.Sort<Int32>(a);
        Console.WriteLine("shuffle " + moved + " " + (Show(a) == "1 2 3 4 5 6 7 8 9 10"));

        Int32[] p = new Int32[] { 1, 2, 3, 4, 5 };
        Int32 count = 1;
        while (Algorithms.NextPermutation<Int32>(p))
            count++;

        Console.WriteLine("perm " + count + " " + (Show(p) == "1 2 3 4 5"));

        // The searches.
        a = new Int32[] { 4, 7, 3, 7, 9 };
        Console.WriteLine("index " + Algorithms.IndexOf<Int32>(a, 3) + " " + Algorithms.LastIndexOf<Int32>(a, 7) + " "
                                    + Algorithms.IndexOf<Int32>(a, 100) + " " + Algorithms.Contains<Int32>(a, 9) + " "
                                    + Algorithms.Count<Int32>(a, 7) + " " + Algorithms.Count<Int32>(a, x => x > 5));

        // The removals: the count of the items that are kept.
        a = new Int32[] { 3, 1, 3, 2, 3, 4 };
        Int32 kept = Algorithms.Remove<Int32>(a, 3);
        Console.WriteLine("remove " + kept + " " + a[0] + " " + a[1] + " " + a[2] + " | "
                                    + Algorithms.RemoveIf<Int32>(new Int32[] { 1, 2, 3, 4, 5, 6 }, x => x % 2 == 0) + " "
                                    + Algorithms.RemoveIf<Int32>(new Int32[] { 1, 2, 3 }, x => false) + " " + 3);

        a = new Int32[] { 1, 1, 2, 3, 3, 3, 4, 4 };
        Int32 uniq = Algorithms.Unique<Int32>(a);
        Console.WriteLine("unique " + uniq + " " + a[0] + " " + a[1] + " " + a[2] + " " + a[3]);

        a = new Int32[] { 1, 2, 3, 4, 5, 6 };
        Int32 split = Algorithms.Partition<Int32>(a, x => x % 2 == 0);
        Boolean good = true;
        for (Int32 k = 0; k < a.Length; k++)
            good = good && ((a[k] % 2 == 0) == (k < split));

        Console.WriteLine("partition " + split + " " + good);

        a = new Int32[] { 1, 2, 3, 4, 5, 6 };
        Int32 split2 = Algorithms.StablePartition<Int32>(a, x => x % 2 == 0);
        Console.WriteLine("stable partition " + Show(a) + " | " + split2);

        Console.WriteLine("equal " + Algorithms.Equal<Int32>(new Int32[] { 1, 2, 3 }, new Int32[] { 1, 2, 3 }) + " "
                                    + Algorithms.Equal<Int32>(new Int32[] { 1, 2, 3 }, new Int32[] { 1, 2, 4 }) + " "
                                    + Algorithms.Mismatch<Int32>(new Int32[] { 1, 2, 3 }, new Int32[] { 1, 2, 4 }) + " "
                                    + Algorithms.LexicographicalCompare<Int32>(new Int32[] { 1, 2 }, new Int32[] { 1, 2 }) + " "
                                    + Algorithms.Mismatch<Int32>(new Int32[] { 1, 2, 3 }, new Int32[] { 1, 2, 3 }));

        // The list and the array.
        List<Int32> list = new List<Int32>();
        list.Add(5); list.Add(2); list.Add(8); list.Add(1); list.Add(3);
        list.Sort();
        String ls = "";
        for (Int32 k = 0; k < list.Count; k++)
            ls += (k == 0? "" : " ") + list[k];

        Console.WriteLine("list " + ls + " | " + list.BinarySearch(3) + " " + list.BinarySearch(4)
                                  + " | " + list.FindIndex(x => x == 3));

        Algorithms.Reverse<Int32>(list.AsSpan());
        list.RemoveAll(x => x > 5);
        list.AddRange(new Int32[] { 7, 7 });
        list.RemoveRange(0, 1);
        String lm = "";
        for (Int32 k = 0; k < list.Count; k++)
            lm += (k == 0? "" : " ") + list[k];

        Console.WriteLine("list more " + lm + " | " + list.Count + " " + list.Find(x => x > 4));

        Int32[] arr = new Int32[] { 3, 1, 2 };
        Array.Sort(arr);
        Console.WriteLine("array " + arr[0] + " " + arr[1] + " " + arr[2] + " | " + Array.IndexOf(arr, 3));

        // The random numbers: the same seed gives the same ones, and the numbers are in the range.
        Random r2 = new Random(99), r3 = new Random(99);
        Boolean same = true, range = true, real = true;
        for (Int32 k = 0; k < 100; k++)
        {
            same = same && r2.NextUInt64() == r3.NextUInt64();
            Int32 n = r2.Next(5, 10);
            range = range && n >= 5 && n < 10;
            Double d = r3.NextDouble();
            real = real && d >= 0 && d < 1;
        }

        Console.WriteLine("random " + same + " " + range + " " + real);
    }
}
