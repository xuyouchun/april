/*
 *  System.dll
 *
 *  ImmutableList<T>: a list that is not changed, the methods that change it give another one.
 */

namespace Collections;

////////// ////////// ////////// ////////// //////////

// A list that cannot be changed: the methods that change it give another list (the items are copied, so it is as slow as it is to copy them).
public class ImmutableList<T> : IReadOnlyList<T>, IEnumerable
{
    private ImmutableList(T[] items)
    {
        __items = items;
    }

    // The list of no items.
    public static ImmutableList<T> Empty => new ImmutableList<T>(new T[0]);

    // A list of a copy of the items.
    public static ImmutableList<T> Create(T[] items)
    {
        T[] copy = new T[items.Length];
        for (Int32 i = 0; i < items.Length; i++)
            copy[i] = items[i];

        return new ImmutableList<T>(copy);
    }

    // A list of the items of the collection.
    public static ImmutableList<T> CreateRange(IEnumerable<T> items)
    {
        List<T> list = new List<T>();
        IEnumerator<T> enumerator = items.GetEnumerator();
        while (enumerator.MoveNext())
            list.Add(enumerator.Current);

        return new ImmutableList<T>(list.ToArray());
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

    // The list with the item at the end.
    public ImmutableList<T> Add(T item) => Insert(__items.Length, item);

    // The list with the items at the end.
    public ImmutableList<T> AddRange(IEnumerable<T> items)
    {
        List<T> list = new List<T>(__items.Length + 4);
        for (Int32 i = 0; i < __items.Length; i++)
            list.Add(__items[i]);

        list.AddRange(items);
        return new ImmutableList<T>(list.ToArray());
    }

    // The list with the item at the index.
    public ImmutableList<T> Insert(Int32 index, T item)
    {
        if (index < 0 || index > __items.Length)
            throw new OutOfRangeException();

        T[] items = new T[__items.Length + 1];
        for (Int32 i = 0; i < index; i++)
            items[i] = __items[i];

        items[index] = item;

        for (Int32 i = index; i < __items.Length; i++)
            items[i + 1] = __items[i];

        return new ImmutableList<T>(items);
    }

    // The list without the item at the index.
    public ImmutableList<T> RemoveAt(Int32 index)
    {
        if (index < 0 || index >= __items.Length)
            throw new OutOfRangeException();

        T[] items = new T[__items.Length - 1];
        for (Int32 i = 0; i < index; i++)
            items[i] = __items[i];

        for (Int32 i = index + 1; i < __items.Length; i++)
            items[i - 1] = __items[i];

        return new ImmutableList<T>(items);
    }

    // The list without the first item that equals it (this one, when there is no one).
    public ImmutableList<T> Remove(T item)
    {
        Int32 index = IndexOf(item);
        if (index < 0)
            return this;

        return RemoveAt(index);
    }

    // The list with the item at the index changed.
    public ImmutableList<T> SetItem(Int32 index, T item)
    {
        if (index < 0 || index >= __items.Length)
            throw new OutOfRangeException();

        T[] items = ToArray();
        items[index] = item;
        return new ImmutableList<T>(items);
    }

    // The empty list.
    public ImmutableList<T> Clear() => Empty;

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


    // The list with the items at the index.
    public ImmutableList<T> InsertRange(Int32 index, IEnumerable<T> items)
    {
        if (index < 0 || index > __items.Length)
            throw new OutOfRangeException();

        List<T> list = new List<T>(__items.Length + 4);
        for (Int32 i = 0; i < index; i++)
            list.Add(__items[i]);

        list.AddRange(items);

        for (Int32 i = index; i < __items.Length; i++)
            list.Add(__items[i]);

        return new ImmutableList<T>(list.ToArray());
    }

    // The list without the items that the predicate accepts.
    public ImmutableList<T> RemoveAll(Delegate<Boolean, T> match)
    {
        List<T> list = new List<T>(__items.Length);
        for (Int32 i = 0; i < __items.Length; i++)
        {
            if (!match(__items[i]))
                list.Add(__items[i]);
        }

        return new ImmutableList<T>(list.ToArray());
    }

    // The list without the count of items from the index.
    public ImmutableList<T> RemoveRange(Int32 index, Int32 count)
    {
        if (index < 0 || count < 0 || index + count > __items.Length)
            throw new OutOfRangeException();

        List<T> list = new List<T>(__items.Length);
        for (Int32 i = 0; i < __items.Length; i++)
        {
            if (i < index || i >= index + count)
                list.Add(__items[i]);
        }

        return new ImmutableList<T>(list.ToArray());
    }

    // The list of the items in the opposite order.
    public ImmutableList<T> Reverse()
    {
        T[] items = new T[__items.Length];
        for (Int32 i = 0; i < __items.Length; i++)
            items[i] = __items[__items.Length - 1 - i];

        return new ImmutableList<T>(items);
    }

    // The list of the items in the order that the comparison tells.
    public ImmutableList<T> Sort(Delegate<Int32, T, T> comparison)
    {
        List<T> list = new List<T>(__items.Length);
        for (Int32 i = 0; i < __items.Length; i++)
            list.Add(__items[i]);

        list.Sort(comparison);
        return new ImmutableList<T>(list.ToArray());
    }

    private T[] __items;
}
