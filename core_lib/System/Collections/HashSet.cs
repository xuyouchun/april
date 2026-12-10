/*
 *  System.dll
 *
 *  HashSet<T>: a set of items, found by their hash codes.
 */

namespace Collections;

////////// ////////// ////////// ////////// //////////

// A set of items that are different (by the equality comparer that is given to the constructor, or by the default equality of the
// type). The order of the items is not the order that they were added in. Contains, Add and Remove take a constant time.
public class HashSet<T> : ISet<T>, IEnumerable
{
    public HashSet() : this(EqualityComparer<T>.Default)
    {
    }

    public HashSet(IEqualityComparer<T> comparer)
    {
        __comparer = comparer;
        __initialize(4);
    }

    // A set of the items of the collection.
    public HashSet(IEnumerable<T> items) : this(EqualityComparer<T>.Default)
    {
        UnionWith(items);
    }

    public HashSet(IEnumerable<T> items, IEqualityComparer<T> comparer) : this(comparer)
    {
        UnionWith(items);
    }

    // The number of items.
    public Int32 Count => __count - __freeCount;

    // Adds the item, returns false if the set has it.
    public Boolean Add(T item)
    {
        Int32 hash = __hash_of(item);
        Int32 bucket = hash & (__buckets.Length - 1);

        for (Int32 i = __buckets[bucket] - 1; i >= 0; i = __next[i])
        {
            if (__hashes[i] == hash && __comparer.Equals(__items[i], item))
                return false;
        }

        Int32 index;
        if (__freeCount > 0)
        {
            index = __freeList;
            __freeList = __next[index];
            __freeCount--;
        }
        else
        {
            if (__count == __items.Length)
            {
                __resize();
                bucket = hash & (__buckets.Length - 1);
            }

            index = __count;
            __count++;
        }

        __hashes[index] = hash;
        __items[index] = item;
        __next[index] = __buckets[bucket] - 1;
        __buckets[bucket] = index + 1;

        return true;
    }

    public Boolean Contains(T item) => __find(item) >= 0;

    // Removes the item, returns false if the set has not it.
    public Boolean Remove(T item)
    {
        Int32 hash = __hash_of(item);
        Int32 bucket = hash & (__buckets.Length - 1);
        Int32 previous = -1;

        for (Int32 i = __buckets[bucket] - 1; i >= 0; i = __next[i])
        {
            if (__hashes[i] == hash && __comparer.Equals(__items[i], item))
            {
                if (previous < 0)
                    __buckets[bucket] = __next[i] + 1;
                else
                    __next[previous] = __next[i];

                __hashes[i] = -1;
                __items[i] = __default;

                __next[i] = __freeList;
                __freeList = i;
                __freeCount++;

                return true;
            }

            previous = i;
        }

        return false;
    }

    // Removes all the items.
    public Void Clear()
    {
        for (Int32 i = 0; i < __buckets.Length; i++)
            __buckets[i] = 0;

        for (Int32 i = 0; i < __count; i++)
        {
            __hashes[i] = -1;
            __items[i] = __default;
        }

        __count = 0;
        __freeList = -1;
        __freeCount = 0;
    }

    // The items of the set that equal the item: false if there is no one.
    public Boolean TryGetValue(T equalValue, out T actualValue)
    {
        Int32 index = __find(equalValue);
        if (index < 0)
        {
            actualValue = __default;
            return false;
        }

        actualValue = __items[index];
        return true;
    }

    // The set has the items of the set and of the collection.
    public Void UnionWith(IEnumerable<T> other)
    {
        IEnumerator<T> enumerator = other.GetEnumerator();
        while (enumerator.MoveNext())
            Add(enumerator.Current);
    }

    // The set has the items that the collection has too.
    public Void IntersectWith(IEnumerable<T> other)
    {
        HashSet<T> keep = new HashSet<T>(__comparer);
        keep.UnionWith(other);

        T[] items = ToArray();
        for (Int32 i = 0; i < items.Length; i++)
        {
            if (!keep.Contains(items[i]))
                Remove(items[i]);
        }
    }

    // The set has not the items that the collection has.
    public Void ExceptWith(IEnumerable<T> other)
    {
        IEnumerator<T> enumerator = other.GetEnumerator();
        while (enumerator.MoveNext())
            Remove(enumerator.Current);
    }

    // The set has the items that only one of the set and the collection has.
    public Void SymmetricExceptWith(IEnumerable<T> other)
    {
        HashSet<T> items = new HashSet<T>(__comparer);
        items.UnionWith(other);

        T[] values = items.ToArray();
        for (Int32 i = 0; i < values.Length; i++)
        {
            if (!Remove(values[i]))
                Add(values[i]);
        }
    }

    // Whether all the items of the set are in the collection.
    public Boolean IsSubsetOf(IEnumerable<T> other)
    {
        HashSet<T> items = new HashSet<T>(__comparer);
        items.UnionWith(other);

        T[] values = ToArray();
        for (Int32 i = 0; i < values.Length; i++)
        {
            if (!items.Contains(values[i]))
                return false;
        }

        return true;
    }

    // Whether all the items of the collection are in the set.
    public Boolean IsSupersetOf(IEnumerable<T> other)
    {
        IEnumerator<T> enumerator = other.GetEnumerator();
        while (enumerator.MoveNext())
        {
            if (!Contains(enumerator.Current))
                return false;
        }

        return true;
    }

    // Whether the set and the collection have an item in common.
    public Boolean Overlaps(IEnumerable<T> other)
    {
        IEnumerator<T> enumerator = other.GetEnumerator();
        while (enumerator.MoveNext())
        {
            if (Contains(enumerator.Current))
                return true;
        }

        return false;
    }

    // Whether the set and the collection have the same items.
    public Boolean SetEquals(IEnumerable<T> other)
    {
        HashSet<T> items = new HashSet<T>(__comparer);
        items.UnionWith(other);

        return items.Count == Count && IsSupersetOf(items);
    }

    // An array of the items.
    public T[] ToArray()
    {
        T[] array = new T[Count];
        Int32 n = 0;

        for (Int32 i = 0; i < __count; i++)
        {
            if (__hashes[i] >= 0)
            {
                array[n] = __items[i];
                n++;
            }
        }

        return array;
    }

    // The enumerator of the items (of the items that the set has when it is called).
    IEnumerator IEnumerable.GetEnumerator() => new ObjectEnumerator<T>(((IEnumerable<T>)this).GetEnumerator());

    public IEnumerator<T> GetEnumerator() => new ArrayEnumerator<T>(ToArray());

    private Int32 __find(T item)
    {
        Int32 hash = __hash_of(item);

        for (Int32 i = __buckets[hash & (__buckets.Length - 1)] - 1; i >= 0; i = __next[i])
        {
            if (__hashes[i] == hash && __comparer.Equals(__items[i], item))
                return i;
        }

        return -1;
    }

    // The hash code of an item, it is not negative: a free slot has -1.
    private Int32 __hash_of(T item) => __comparer.GetHashCode(item) & 2147483647;

    private Void __resize()
    {
        Int32 size = __items.Length * 2;

        Int32[] hashes = new Int32[size];
        Int32[] next = new Int32[size];
        T[] items = new T[size];

        for (Int32 i = 0; i < __count; i++)
        {
            hashes[i] = __hashes[i];
            items[i] = __items[i];
        }

        Int32[] buckets = new Int32[size];
        for (Int32 i = 0; i < __count; i++)
        {
            if (hashes[i] >= 0)
            {
                Int32 bucket = hashes[i] & (size - 1);
                next[i] = buckets[bucket] - 1;
                buckets[bucket] = i + 1;
            }
            else
            {
                next[i] = __next[i];
            }
        }

        __hashes = hashes;
        __next = next;
        __items = items;
        __buckets = buckets;
    }

    private Void __initialize(Int32 size)
    {
        __buckets = new Int32[size];
        __next = new Int32[size];
        __hashes = new Int32[size];
        __items = new T[size];

        __count = 0;
        __freeList = -1;
        __freeCount = 0;
    }

    private Int32[] __buckets;          // The first index + 1 of each hash, 0 for none.
    private Int32[] __next;             // The next index of the chain, or of the free slots.
    private Int32[] __hashes;           // The hash of each item, -1 for a free slot.
    private T[] __items;
    private Int32 __count;              // The slots that are used or were used.
    private Int32 __freeList;           // The first free slot, -1 for none.
    private Int32 __freeCount;
    private IEqualityComparer<T> __comparer;
    private T __default;                // The default value, for the slots that are freed.
}
