/*
 *  System.dll
 *
 *  The sets as a read only interface, the views that cannot be changed (ReadOnlyCollection, ReadOnlyDictionary) and the arrays that
 *  cannot be changed (ImmutableArray).
 */

namespace Collections;

////////// ////////// ////////// ////////// //////////

// A set of items that is read (HashSet, SortedSet).
public interface IReadOnlySet<T> : IReadOnlyCollection<T>
{
    Boolean Contains(T item);

    // Whether all the items of the set are in the collection.
    Boolean IsSubsetOf(IEnumerable<T> other);

    // Whether all the items of the collection are in the set.
    Boolean IsSupersetOf(IEnumerable<T> other);

    // Whether the set and the collection have an item in common.
    Boolean Overlaps(IEnumerable<T> other);

    // Whether the set and the collection have the same items.
    Boolean SetEquals(IEnumerable<T> other);
}

////////// ////////// ////////// ////////// //////////

// A set of items that can be added to (HashSet, SortedSet).
public interface ISet<T> : IReadOnlySet<T>
{
    // Adds the item, tells whether it was added (false when the set has it).
    Boolean Add(T item);
}

////////// ////////// ////////// ////////// //////////

// A list that cannot be changed through this object: it shows the items of the list that it is made of (it sees the changes of that list).
public class ReadOnlyCollection<T> : IReadOnlyList<T>, IEnumerable
{
    public ReadOnlyCollection(IList<T> list)
    {
        if (list == null)
            throw new NullReferenceException();

        __list = list;
    }

    public Int32 Count => __list.Count;

    public T this[Int32 index] => __list[index];

    public Boolean Contains(T item) => __list.Contains(item);

    public Int32 IndexOf(T item) => __list.IndexOf(item);

    public Void CopyTo(T[] array, Int32 arrayIndex)
    {
        __list.CopyTo(array, arrayIndex);
    }

    IEnumerator IEnumerable.GetEnumerator() => new ObjectEnumerator<T>(((IEnumerable<T>)this).GetEnumerator());

    public IEnumerator<T> GetEnumerator() => __list.GetEnumerator();

    private IList<T> __list;
}

////////// ////////// ////////// ////////// //////////

// A dictionary that cannot be changed through this object: it shows the keys and the values of the dictionary that it is made of.
public class ReadOnlyDictionary<TKey, TValue> : IReadOnlyDictionary<TKey, TValue>, IEnumerable
{
    public ReadOnlyDictionary(IReadOnlyDictionary<TKey, TValue> dictionary)
    {
        if (dictionary == null)
            throw new NullReferenceException();

        __dictionary = dictionary;
    }

    public Int32 Count => __dictionary.Count;

    public TValue this[TKey key] => __dictionary[key];

    public Boolean ContainsKey(TKey key) => __dictionary.ContainsKey(key);

    public Boolean TryGetValue(TKey key, out TValue value) => __dictionary.TryGetValue(key, out value);

    public IReadOnlyCollection<TKey> Keys => __dictionary.Keys;

    public IReadOnlyCollection<TValue> Values => __dictionary.Values;

    IEnumerator IEnumerable.GetEnumerator() => new ObjectEnumerator<KeyValuePair<TKey, TValue>>(((IEnumerable<KeyValuePair<TKey, TValue>>)this).GetEnumerator());

    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => __dictionary.GetEnumerator();

    private IReadOnlyDictionary<TKey, TValue> __dictionary;
}

////////// ////////// ////////// ////////// //////////

// An array that cannot be changed: the methods that change it give another array (the items are copied, so it is as slow as it is to copy them).
public class ImmutableArray<T> : IReadOnlyList<T>, IEnumerable
{
    private ImmutableArray(T[] items)
    {
        __items = items;
    }

    // The array of no items.
    public static ImmutableArray<T> Empty => new ImmutableArray<T>(new T[0]);

    // An array of a copy of the items.
    public static ImmutableArray<T> Create(T[] items)
    {
        T[] copy = new T[items.Length];
        for (Int32 i = 0; i < items.Length; i++)
            copy[i] = items[i];

        return new ImmutableArray<T>(copy);
    }

    // An array of the items of the collection.
    public static ImmutableArray<T> CreateRange(IEnumerable<T> items)
    {
        List<T> list = new List<T>();
        IEnumerator<T> enumerator = items.GetEnumerator();
        while (enumerator.MoveNext())
            list.Add(enumerator.Current);

        return new ImmutableArray<T>(list.ToArray());
    }

    public Int32 Count => __items.Length;

    public Int32 Length => __items.Length;

    public Boolean IsEmpty => __items.Length == 0;

    public T this[Int32 index] => __items[index];

    public Int32 IndexOf(T item) => IndexOf(item, EqualityComparer<T>.Default);

    public Int32 IndexOf(T item, IEqualityComparer<T> comparer)
    {
        for (Int32 i = 0; i < __items.Length; i++)
        {
            if (comparer.Equals(__items[i], item))
                return i;
        }

        return -1;
    }

    public Boolean Contains(T item) => IndexOf(item) >= 0;

    // The array with the item at the end.
    public ImmutableArray<T> Add(T item) => Insert(__items.Length, item);

    // The array with the items at the end.
    public ImmutableArray<T> AddRange(IEnumerable<T> items)
    {
        List<T> list = new List<T>(__items.Length + 4);
        for (Int32 i = 0; i < __items.Length; i++)
            list.Add(__items[i]);

        list.AddRange(items);
        return new ImmutableArray<T>(list.ToArray());
    }

    // The array with the item at the index.
    public ImmutableArray<T> Insert(Int32 index, T item)
    {
        if (index < 0 || index > __items.Length)
            throw new OutOfRangeException();

        T[] items = new T[__items.Length + 1];
        for (Int32 i = 0; i < index; i++)
            items[i] = __items[i];

        items[index] = item;

        for (Int32 i = index; i < __items.Length; i++)
            items[i + 1] = __items[i];

        return new ImmutableArray<T>(items);
    }

    // The array without the item at the index.
    public ImmutableArray<T> RemoveAt(Int32 index)
    {
        if (index < 0 || index >= __items.Length)
            throw new OutOfRangeException();

        T[] items = new T[__items.Length - 1];
        for (Int32 i = 0; i < index; i++)
            items[i] = __items[i];

        for (Int32 i = index + 1; i < __items.Length; i++)
            items[i - 1] = __items[i];

        return new ImmutableArray<T>(items);
    }

    // The array without the first item that equals it (this one, when there is no one).
    public ImmutableArray<T> Remove(T item)
    {
        Int32 index = IndexOf(item);
        if (index < 0)
            return this;

        return RemoveAt(index);
    }

    // The array with the item at the index changed.
    public ImmutableArray<T> SetItem(Int32 index, T item)
    {
        if (index < 0 || index >= __items.Length)
            throw new OutOfRangeException();

        T[] items = ToArray();
        items[index] = item;
        return new ImmutableArray<T>(items);
    }

    // The empty array.
    public ImmutableArray<T> Clear() => Empty;

    // A mutable array of a copy of the items.
    public T[] ToArray()
    {
        T[] copy = new T[__items.Length];
        for (Int32 i = 0; i < __items.Length; i++)
            copy[i] = __items[i];

        return copy;
    }

    // The items, they cannot be changed.
    public ReadOnlySpan<T> AsSpan() => new ReadOnlySpan<T>(__items);

    IEnumerator IEnumerable.GetEnumerator() => new ObjectEnumerator<T>(((IEnumerable<T>)this).GetEnumerator());

    public IEnumerator<T> GetEnumerator() => new ArrayEnumerator<T>(__items);

    private T[] __items;
}
