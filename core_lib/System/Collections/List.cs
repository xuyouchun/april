/*
 *  System.dll
 *
 *  List<T>: a list of items.
 */

namespace Collections;

////////// ////////// ////////// ////////// //////////

// A list of items, in the order they were added.
//
// Contains, IndexOf and Remove compare the items by the comparer that is given to the
// constructor, or by the default equality of the type.
public class List<T> : IList<T>, IReadOnlyList<T>, IEnumerable
{
    public List()
    {
        __items = new T[4];
        __count = 0;
    }

    // Creates a list with room for the specified number of items.
    public List(Int32 capacity)
    {
        if (capacity < 4)
            capacity = 4;

        __items = new T[capacity];
        __count = 0;
    }

    // Creates a list that compares its items with the comparer.
    public List(IEqualityComparer<T> comparer)
    {
        __items = new T[4];
        __count = 0;
        __comparer = comparer;
    }

    // Items are not read only.
    public Boolean IsReadOnly => false;

    // A view of the list that cannot be changed (it follows the changes of the list).
    public ReadOnlyCollection<T> AsReadOnly() => new ReadOnlyCollection<T>(this);

    // The number of items.
    public Int32 Count => __count;

    // The item at the specified index.
    public T this[Int32 index]
    {
        get
        {
            if (index < 0 || index >= __count)
                throw new OutOfRangeException();

            return __items[index];
        }

        set
        {
            if (index < 0 || index >= __count)
                throw new OutOfRangeException();

            __items[index] = value;
        }
    }

    // Adds an item at the end.
    public Void Add(T item)
    {
        __reserve(__count + 1);

        __items[__count] = item;
        __count++;
    }

    // Inserts an item at the specified index.
    public Void Insert(Int32 index, T item)
    {
        if (index < 0 || index > __count)
            throw new OutOfRangeException();

        __reserve(__count + 1);

        for (Int32 i = __count; i > index; i--)
            __items[i] = __items[i - 1];

        __items[index] = item;
        __count++;
    }

    // Removes the item at the specified index.
    public Void RemoveAt(Int32 index)
    {
        if (index < 0 || index >= __count)
            throw new OutOfRangeException();

        for (Int32 i = index; i < __count - 1; i++)
            __items[i] = __items[i + 1];

        __count--;
        __items[__count] = __default;
    }

    // Removes all the items.
    public Void Clear()
    {
        for (Int32 i = 0; i < __count; i++)
            __items[i] = __default;

        __count = 0;
    }

    // Returns an array of the items.
    public T[] ToArray()
    {
        T[] array = new T[__count];

        for (Int32 i = 0; i < __count; i++)
            array[i] = __items[i];

        return array;
    }

    // Returns the index of the first item that equals it, -1 if there is no one.
    public Int32 IndexOf(T item)
    {
        IEqualityComparer<T> comparer = __GetComparer();

        for (Int32 i = 0; i < __count; i++)
        {
            if (comparer.Equals(__items[i], item))
                return i;
        }

        return -1;
    }

    // Returns whether the list has an item that equals it.
    public Boolean Contains(T item) => IndexOf(item) >= 0;

    // Removes the first item that equals it, returns false if there is no one.
    public Boolean Remove(T item)
    {
        Int32 index = IndexOf(item);
        if (index < 0)
            return false;

        RemoveAt(index);
        return true;
    }

    // Copies the items to an array, starting at the index of the array.
    public Void CopyTo(T[] array, Int32 arrayIndex)
    {
        if (arrayIndex < 0 || arrayIndex + __count > array.Length)
            throw new OutOfRangeException();

        for (Int32 i = 0; i < __count; i++)
            array[arrayIndex + i] = __items[i];
    }

    // The items as a span: the algorithms (Algorithms.*) work on it. It is valid until an item is added or removed.
    public Span<T> AsSpan() => new Span<T>(__items, 0, __count);

    // Sorts the items in the default order of the type (see Comparer<T>.Default); not stable.
    public Void Sort() => Algorithms.Sort<T, ComparerBox<T>>(AsSpan(), new ComparerBox<T>(Comparer<T>.Default));

    public Void Sort(Comparison<T> comparison) => Algorithms.Sort<T>(AsSpan(), comparison);

    public Void Sort<TComparer>(TComparer comparer) where TComparer : IComparer<T> => Algorithms.Sort<T, TComparer>(AsSpan(), comparer);

    // Sorts the items: the ones that are equal stay in their order.
    public Void StableSort() => Algorithms.StableSort<T, ComparerBox<T>>(AsSpan(), new ComparerBox<T>(Comparer<T>.Default));

    public Void StableSort(Comparison<T> comparison) => Algorithms.StableSort<T>(AsSpan(), comparison);

    public Void StableSort<TComparer>(TComparer comparer) where TComparer : IComparer<T>
        => Algorithms.StableSort<T, TComparer>(AsSpan(), comparer);

    // (The items in the opposite order: Algorithms.Reverse(list.AsSpan()); Reverse() is the one of Linq, that gives a sequence.)

    // The index of the item in a list that is sorted; when there is none, the complement (~) of the index where it would be.
    public Int32 BinarySearch(T item)
        => Algorithms.BinarySearch<T, ComparerBox<T>>(AsSpan(), item, new ComparerBox<T>(Comparer<T>.Default));

    public Int32 BinarySearch(T item, Comparison<T> comparison) => Algorithms.BinarySearch<T>(AsSpan(), item, comparison);

    // Adds the items at the end.
    public Void AddRange(IEnumerable<T> items)
    {
        IEnumerator<T> enumerator = items.GetEnumerator();
        while (enumerator.MoveNext())
            Add(enumerator.Current);
    }

    // Inserts the items at the index.
    public Void InsertRange(Int32 index, IEnumerable<T> items)
    {
        if (index < 0 || index > __count)
            throw new OutOfRangeException();

        List<T> copy = new List<T>();
        copy.AddRange(items);

        Int32 n = copy.Count;
        __reserve(__count + n);

        for (Int32 i = __count - 1; i >= index; i--)
            __items[i + n] = __items[i];

        for (Int32 i = 0; i < n; i++)
            __items[index + i] = copy.__items[i];

        __count += n;
    }

    // Removes the items of the range.
    public Void RemoveRange(Int32 index, Int32 count)
    {
        if (index < 0 || count < 0 || index > __count - count)
            throw new OutOfRangeException();

        for (Int32 i = index; i < __count - count; i++)
            __items[i] = __items[i + count];

        for (Int32 i = __count - count; i < __count; i++)
            __items[i] = __default;

        __count -= count;
    }

    // Removes the items that the predicate accepts, returns their count.
    public Int32 RemoveAll(Predicate<T> match)
    {
        Int32 kept = Algorithms.RemoveIf<T>(AsSpan(), match);
        Int32 removed = __count - kept;

        for (Int32 i = kept; i < __count; i++)
            __items[i] = __default;

        __count = kept;
        return removed;
    }

    // A new list with the items of the range.
    public List<T> GetRange(Int32 index, Int32 count)
    {
        if (index < 0 || count < 0 || index > __count - count)
            throw new OutOfRangeException();

        List<T> list = new List<T>(count);
        for (Int32 i = 0; i < count; i++)
            list.Add(__items[index + i]);

        return list;
    }

    public Boolean Exists(Predicate<T> match) => Algorithms.IndexOf<T>(AsSpan(), match) >= 0;

    public Boolean TrueForAll(Predicate<T> match) => Algorithms.All<T>(AsSpan(), match);

    // The index of the first (last) item that the predicate accepts, -1 if there is none.
    public Int32 FindIndex(Predicate<T> match) => Algorithms.IndexOf<T>(AsSpan(), match);

    public Int32 FindLastIndex(Predicate<T> match) => Algorithms.LastIndexOf<T>(AsSpan(), match);

    // The first (last) item that the predicate accepts: the default value of T if there is none.
    public T Find(Predicate<T> match)
    {
        Int32 index = FindIndex(match);
        return index < 0? __default : __items[index];
    }

    public T FindLast(Predicate<T> match)
    {
        Int32 index = FindLastIndex(match);
        return index < 0? __default : __items[index];
    }

    // The items that the predicate accepts.
    public List<T> FindAll(Predicate<T> match)
    {
        List<T> list = new List<T>();
        for (Int32 i = 0; i < __count; i++)
        {
            if (match(__items[i]))
                list.Add(__items[i]);
        }

        return list;
    }

    // Calls the action for each item.
    public Void ForEach(Action<T> action)
    {
        for (Int32 i = 0; i < __count; i++)
            action(__items[i]);
    }

    // Returns the enumerator of the items, that foreach uses.
    // The enumerator of the items as objects (the explicit member is before the other one: foreach takes the last).
    IEnumerator IEnumerable.GetEnumerator() => new ObjectEnumerator<T>(new ListEnumerator<T>(this));

    public IEnumerator<T> GetEnumerator() => new ListEnumerator<T>(this);

    private IEqualityComparer<T> __GetComparer()
        => __comparer == null? EqualityComparer<T>.Default : __comparer;

    private Void __reserve(Int32 count)
    {
        if (count <= __items.Length)
            return;

        Int32 capacity = __items.Length * 2;
        if (capacity < count)
            capacity = count;

        T[] items = new T[capacity];
        for (Int32 i = 0; i < __count; i++)
            items[i] = __items[i];

        __items = items;
    }

    // The storage of the items: for the enumerator.
    public T[] __items;
    public Int32 __count;
    private T __default;        // The default value of T, the items that are removed.
    private IEqualityComparer<T> __comparer;
}
