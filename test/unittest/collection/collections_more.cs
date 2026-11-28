// HashSet, SortedSet, SortedDictionary, PriorityQueue, LinkedList, BitArray, and the new members of Dictionary (TryAdd,
// GetValueOrDefault, ContainsValue, Remove with the value).

/* EXPECT

hashset 4 True False True False
hashset ops 1 2 3 4 5 | 3 4 | 1 2 | 1 2 5 6 | True True True False
hashset big 500 True
sortedset 1 3 5 7 9 | 1 9 | True False | 3 5 7 9
sortedset floor 5 7 True False 9 9
sorteddict a=1 b=2 c=3 | 3 a c | False True 2
sorteddict floor b d False
sorteddict big True True
priority a b c d | 4 0
priority big True
linked 1 2 3 4 | 4 1 4 | True False
linked ops 0 1 25 3 4 | 5 1
bitarray 10 3 True 1 4 True False 7
dictionary True False 0 9 True False 5 True 7

*/

import System;

using System;
using System.Collections;

class Program
{
    static String Join(Int32[] items)
    {
        String r = "";
        for (Int32 k = 0; k < items.Length; k++)
            r += (k == 0? "" : " ") + items[k];

        return r;
    }

    static Int32[] Sorted(HashSet<Int32> set)
    {
        Int32[] items = set.ToArray();
        Array.Sort(items);
        return items;
    }

    static Int32[] Keys(SortedDictionary<Int32, Int32> d)
    {
        List<Int32> keys = new List<Int32>();
        IEnumerator<KeyValuePair<Int32, Int32>> e = d.GetEnumerator();
        while (e.MoveNext())
            keys.Add(e.Current.Key);

        return keys.ToArray();
    }

    [EntryPoint]
    public static void Main()
    {
        HashSet<Int32> set = new HashSet<Int32>();
        set.Add(1); set.Add(2); set.Add(3);
        Boolean again = set.Add(2);
        set.Add(4);
        Console.WriteLine("hashset " + set.Count + " " + set.Contains(3) + " " + set.Contains(9) + " " + set.Remove(1) + " " + again);

        HashSet<Int32> a = new HashSet<Int32>(new Int32[] { 1, 2, 3, 4 });
        HashSet<Int32> b = new HashSet<Int32>(new Int32[] { 3, 4, 5 });
        HashSet<Int32> union = new HashSet<Int32>(a);
        union.UnionWith(b);
        HashSet<Int32> inter = new HashSet<Int32>(a);
        inter.IntersectWith(b);
        HashSet<Int32> diff = new HashSet<Int32>(a);
        diff.ExceptWith(b);
        HashSet<Int32> sym = new HashSet<Int32>(a);
        sym.SymmetricExceptWith(new Int32[] { 3, 4, 5, 6 });
        Console.WriteLine("hashset ops " + Join(Sorted(union)) + " | " + Join(Sorted(inter)) + " | " + Join(Sorted(diff)) + " | "
                          + Join(Sorted(sym)) + " | " + new HashSet<Int32>(new Int32[] { 1, 2 }).IsSubsetOf(a) + " "
                          + a.IsSupersetOf(new Int32[] { 1, 4 }) + " " + a.Overlaps(b) + " " + a.SetEquals(b));

        HashSet<Int32> big = new HashSet<Int32>();
        for (Int32 k = 0; k < 1000; k++)
            big.Add(k);

        for (Int32 k = 0; k < 1000; k += 2)
            big.Remove(k);

        Console.WriteLine("hashset big " + big.Count + " " + (big.Contains(999) && !big.Contains(998)));

        SortedSet<Int32> sorted = new SortedSet<Int32>();
        Int32[] input = new Int32[] { 5, 1, 9, 3, 7, 5, 1 };
        for (Int32 k = 0; k < input.Length; k++)
            sorted.Add(input[k]);

        Console.WriteLine("sortedset " + Join(sorted.ToArray()) + " | " + sorted.Min + " " + sorted.Max + " | " + sorted.Remove(1) + " "
                          + sorted.Remove(100) + " | " + Join(sorted.ToArray()));

        Int32 floor, ceiling, f2, c2;
        Boolean hasFloor = sorted.TryGetFloor(6, out floor);
        Boolean hasCeil = sorted.TryGetCeiling(6, out ceiling);
        Boolean none = sorted.TryGetFloor(0, out f2);
        sorted.TryGetFloor(100, out f2);
        sorted.TryGetCeiling(8, out c2);
        Console.WriteLine("sortedset floor " + floor + " " + ceiling + " " + hasFloor + " " + none + " " + f2 + " " + c2);

        SortedDictionary<String, Int32> dict = new SortedDictionary<String, Int32>();
        dict.Add("c", 3); dict.Add("a", 1); dict.Add("b", 2);
        String order = "";
        IEnumerator<KeyValuePair<String, Int32>> e = dict.GetEnumerator();
        while (e.MoveNext())
            order += (order == ""? "" : " ") + e.Current.Key + "=" + e.Current.Value;

        Console.WriteLine("sorteddict " + order + " | " + dict.Count + " " + dict.MinKey + " " + dict.MaxKey + " | " + dict.ContainsKey("z") + " "
                          + dict.Remove("c") + " " + dict.Count);

        dict.Add("d", 4);
        String fk, ck, nk;
        Int32 fv, cv, nv;
        dict.TryGetFloor("bb", out fk, out fv);
        dict.TryGetCeiling("bb", out ck, out cv);
        Boolean lower = dict.TryGetFloor("A", out nk, out nv);
        Console.WriteLine("sorteddict floor " + fk + " " + ck + " " + lower);

        SortedDictionary<Int32, Int32> many = new SortedDictionary<Int32, Int32>();
        Random random = new Random(5);
        for (Int32 k = 0; k < 2000; k++)
            many[random.Next(500)] = k;

        for (Int32 k = 0; k < 500; k += 3)
            many.Remove(k);

        Int32[] keys = Keys(many);
        Boolean noThirds = true;
        for (Int32 k = 0; k < keys.Length; k++)
            noThirds = noThirds && keys[k] % 3 != 0;

        Console.WriteLine("sorteddict big " + Algorithms.IsSorted<Int32>(keys) + " " + noThirds);

        PriorityQueue<String, Int32> queue = new PriorityQueue<String, Int32>();
        queue.Enqueue("c", 3); queue.Enqueue("a", 1); queue.Enqueue("d", 4); queue.Enqueue("b", 2);
        Int32 n = queue.Count;
        String q = queue.Dequeue() + " " + queue.Dequeue() + " " + queue.Dequeue() + " " + queue.Dequeue();
        Console.WriteLine("priority " + q + " | " + n + " " + queue.Count);

        PriorityQueue<Int32, Int32> pq = new PriorityQueue<Int32, Int32>();
        for (Int32 k = 0; k < 1000; k++)
            pq.Enqueue(k, random.Next(10000));

        Int32 last = -1;
        Boolean okOrder = true;
        Int32 priority, element;
        while (pq.TryDequeue(out element, out priority))
        {
            okOrder = okOrder && priority >= last;
            last = priority;
        }

        Console.WriteLine("priority big " + okOrder);

        LinkedList<Int32> list = new LinkedList<Int32>();
        list.AddLast(2); list.AddLast(3); list.AddFirst(1); list.AddLast(4);
        Console.WriteLine("linked " + Join(list.ToArray()) + " | " + list.Count + " " + list.First.Value + " " + list.Last.Value + " | "
                          + list.Contains(3) + " " + list.Contains(9));

        LinkedListNode<Int32> three = list.Find(3);
        list.AddBefore(three, 25);
        list.AddFirst(0);
        list.Remove(2);
        list.AddLast(4);
        list.RemoveLast();
        Console.WriteLine("linked ops " + Join(list.ToArray()) + " | " + list.Count + " " + list.First.Next.Value);

        BitArray bits = new BitArray(10);
        bits[1] = true; bits[4] = true; bits[9] = true;
        BitArray other = new BitArray(10, false);
        other.Set(4, true); other.Set(5, true);
        BitArray both = new BitArray(bits).And(other);
        BitArray either = new BitArray(bits).Or(other);
        Console.WriteLine("bitarray " + bits.Length + " " + bits.CountOnes() + " " + bits.Get(4) + " " + both.CountOnes() + " " + either.CountOnes()
                          + " " + new BitArray(5, true).All() + " " + new BitArray(5).Any() + " " + new BitArray(bits).Not().CountOnes());

        Dictionary<String, Int32> d = new Dictionary<String, Int32>();
        Boolean added = d.TryAdd("x", 0);
        Boolean added2 = d.TryAdd("x", 5);
        d.Add("y", 7);
        Int32 removed;
        Boolean gone = d.Remove("y", out removed);
        Console.WriteLine("dictionary " + added + " " + added2 + " " + d["x"] + " " + d.GetValueOrDefault("q", 9) + " " + d.ContainsValue(0) + " "
                          + d.ContainsValue(7) + " " + (d.GetValueOrDefault("z") + 5) + " " + gone + " " + removed);
    }
}
