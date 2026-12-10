/*
 *  System.dll
 *
 *  SortedDictionary<TKey, TValue> and SortedSet<T>: the items are in the order of the keys, found in a time of log(n) (an AVL tree).
 */

namespace Collections;

////////// ////////// ////////// ////////// //////////

// A node of the tree.
internal class AvlNode<TKey, TValue>
{
    public AvlNode(TKey key, TValue value)
    {
        Key = key;
        Value = value;
        Height = 1;
    }

    public TKey Key;
    public TValue Value;
    public AvlNode<TKey, TValue> Left;
    public AvlNode<TKey, TValue> Right;
    public Int32 Height;
}

// A balanced tree of keys and values: what the sorted collections are made of.
internal class AvlTree<TKey, TValue>
{
    public AvlTree(IComparer<TKey> comparer)
    {
        __comparer = comparer;
    }

    public Int32 Count => __count;

    public AvlNode<TKey, TValue> Root => __root;

    // The node of the key, null if there is none.
    public AvlNode<TKey, TValue> Find(TKey key)
    {
        AvlNode<TKey, TValue> node = __root;

        while (node != null)
        {
            Int32 order = __comparer.Compare(key, node.Key);
            if (order == 0)
                return node;

            node = order < 0? node.Left : node.Right;
        }

        return null;
    }

    // Adds the key; when it is in the tree already, the value is set if replace is true. Returns whether the key was added.
    public Boolean Insert(TKey key, TValue value, Boolean replace)
    {
        __added = false;
        __found = false;
        __root = __Insert(__root, key, value, replace);

        if (__added)
            __count++;

        return __added;
    }

    // Whether the key was in the tree after the last Insert (it is an error to add it, for a dictionary).
    public Boolean Found => __found;

    // Removes the key, returns whether it was in the tree.
    public Boolean Remove(TKey key)
    {
        __removed = false;
        __root = __Remove(__root, key);

        if (__removed)
            __count--;

        return __removed;
    }

    public Void Clear()
    {
        __root = null;
        __count = 0;
    }

    // The nodes in the order of the keys.
    public AvlNode<TKey, TValue>[] Nodes()
    {
        AvlNode<TKey, TValue>[] nodes = new AvlNode<TKey, TValue>[__count];
        Int32 n = 0;
        __Walk(__root, nodes, ref n);

        return nodes;
    }

    // The node that has the largest key that is not after the key (the smallest key that is not before it): null if there is none.
    public AvlNode<TKey, TValue> Floor(TKey key)
    {
        AvlNode<TKey, TValue> node = __root, best = null;

        while (node != null)
        {
            Int32 order = __comparer.Compare(key, node.Key);
            if (order == 0)
                return node;

            if (order < 0)
            {
                node = node.Left;
            }
            else
            {
                best = node;
                node = node.Right;
            }
        }

        return best;
    }

    public AvlNode<TKey, TValue> Ceiling(TKey key)
    {
        AvlNode<TKey, TValue> node = __root, best = null;

        while (node != null)
        {
            Int32 order = __comparer.Compare(key, node.Key);
            if (order == 0)
                return node;

            if (order > 0)
            {
                node = node.Right;
            }
            else
            {
                best = node;
                node = node.Left;
            }
        }

        return best;
    }

    public AvlNode<TKey, TValue> Smallest()
    {
        AvlNode<TKey, TValue> node = __root;
        while (node != null && node.Left != null)
            node = node.Left;

        return node;
    }

    public AvlNode<TKey, TValue> Largest()
    {
        AvlNode<TKey, TValue> node = __root;
        while (node != null && node.Right != null)
            node = node.Right;

        return node;
    }

    private static Int32 __HeightOf(AvlNode<TKey, TValue> node) => node == null? 0 : node.Height;

    private static Void __Update(AvlNode<TKey, TValue> node)
    {
        Int32 left = __HeightOf(node.Left), right = __HeightOf(node.Right);
        node.Height = (left > right? left : right) + 1;
    }

    private static AvlNode<TKey, TValue> __RotateRight(AvlNode<TKey, TValue> node)
    {
        AvlNode<TKey, TValue> pivot = node.Left;
        node.Left = pivot.Right;
        pivot.Right = node;

        __Update(node);
        __Update(pivot);
        return pivot;
    }

    private static AvlNode<TKey, TValue> __RotateLeft(AvlNode<TKey, TValue> node)
    {
        AvlNode<TKey, TValue> pivot = node.Right;
        node.Right = pivot.Left;
        pivot.Left = node;

        __Update(node);
        __Update(pivot);
        return pivot;
    }

    private static AvlNode<TKey, TValue> __Balance(AvlNode<TKey, TValue> node)
    {
        __Update(node);
        Int32 balance = __HeightOf(node.Left) - __HeightOf(node.Right);

        if (balance > 1)
        {
            if (__HeightOf(node.Left.Left) < __HeightOf(node.Left.Right))
                node.Left = __RotateLeft(node.Left);

            return __RotateRight(node);
        }

        if (balance < -1)
        {
            if (__HeightOf(node.Right.Right) < __HeightOf(node.Right.Left))
                node.Right = __RotateRight(node.Right);

            return __RotateLeft(node);
        }

        return node;
    }

    private AvlNode<TKey, TValue> __Insert(AvlNode<TKey, TValue> node, TKey key, TValue value, Boolean replace)
    {
        if (node == null)
        {
            __added = true;
            return new AvlNode<TKey, TValue>(key, value);
        }

        Int32 order = __comparer.Compare(key, node.Key);

        if (order == 0)
        {
            __found = true;

            if (replace)
                node.Value = value;

            return node;
        }

        if (order < 0)
            node.Left = __Insert(node.Left, key, value, replace);
        else
            node.Right = __Insert(node.Right, key, value, replace);

        return __Balance(node);
    }

    private AvlNode<TKey, TValue> __Remove(AvlNode<TKey, TValue> node, TKey key)
    {
        if (node == null)
            return null;

        Int32 order = __comparer.Compare(key, node.Key);

        if (order < 0)
        {
            node.Left = __Remove(node.Left, key);
        }
        else if (order > 0)
        {
            node.Right = __Remove(node.Right, key);
        }
        else
        {
            __removed = true;

            if (node.Left == null)
                return node.Right;

            if (node.Right == null)
                return node.Left;

            // The node takes the item that follows it, that is removed from the right.
            AvlNode<TKey, TValue> next = node.Right;
            while (next.Left != null)
                next = next.Left;

            node.Key = next.Key;
            node.Value = next.Value;

            Boolean removed = __removed;
            node.Right = __Remove(node.Right, next.Key);
            __removed = removed;
        }

        return __Balance(node);
    }

    private Void __Walk(AvlNode<TKey, TValue> node, AvlNode<TKey, TValue>[] nodes, ref Int32 n)
    {
        if (node == null)
            return;

        __Walk(node.Left, nodes, ref n);
        nodes[n] = node;
        n++;
        __Walk(node.Right, nodes, ref n);
    }

    private AvlNode<TKey, TValue> __root;
    private Int32 __count;
    private IComparer<TKey> __comparer;
    private Boolean __added;
    private Boolean __found;
    private Boolean __removed;
}

////////// ////////// ////////// ////////// //////////

// A dictionary whose keys are in order (the order of the comparer that is given to the constructor, or the default order of the
// type): the keys, the values and the enumerator go in it. Add, Remove and the search take a time of log(n).
public class SortedDictionary<TKey, TValue> : IDictionary<TKey, TValue>, IEnumerable
{
    public SortedDictionary() : this(Comparer<TKey>.Default)
    {
    }

    public SortedDictionary(IComparer<TKey> comparer)
    {
        __tree = new AvlTree<TKey, TValue>(comparer);
    }

    public Int32 Count => __tree.Count;

    public Boolean IsReadOnly => false;

    public TValue this[TKey key]
    {
        get
        {
            AvlNode<TKey, TValue> node = __tree.Find(key);
            if (node == null)
                throw new KeyNotFoundException("The key is not in the dictionary.");

            return node.Value;
        }

        set
        {
            __tree.Insert(key, value, true);
        }
    }

    public Void Add(TKey key, TValue value)
    {
        __tree.Insert(key, value, false);

        if (__tree.Found)
            throw new InvalidOperationException("The key is in the dictionary already.");
    }

    public Void Set(TKey key, TValue value)
    {
        __tree.Insert(key, value, true);
    }

    public Boolean ContainsKey(TKey key) => __tree.Find(key) != null;

    public Boolean TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        AvlNode<TKey, TValue> node = __tree.Find(key);
        if (node == null)
        {
            value = __defaultValue;
            return false;
        }

        value = node.Value;
        return true;
    }

    public Boolean Remove(TKey key) => __tree.Remove(key);

    public Void Clear()
    {
        __tree.Clear();
    }

    // The keys (the values), in the order of the keys.
    public IReadOnlyCollection<TKey> Keys
    {
        get
        {
            List<TKey> keys = new List<TKey>();
            AvlNode<TKey, TValue>[] nodes = __tree.Nodes();

            for (Int32 i = 0; i < nodes.Length; i++)
                keys.Add(nodes[i].Key);

            return keys;
        }
    }

    public IReadOnlyCollection<TValue> Values
    {
        get
        {
            List<TValue> values = new List<TValue>();
            AvlNode<TKey, TValue>[] nodes = __tree.Nodes();

            for (Int32 i = 0; i < nodes.Length; i++)
                values.Add(nodes[i].Value);

            return values;
        }
    }

    // The smallest (largest) key; InvalidOperationException when the dictionary is empty.
    public TKey MinKey
    {
        get
        {
            AvlNode<TKey, TValue> node = __tree.Smallest();
            if (node == null)
                throw new InvalidOperationException("The dictionary is empty.");

            return node.Key;
        }
    }

    public TKey MaxKey
    {
        get
        {
            AvlNode<TKey, TValue> node = __tree.Largest();
            if (node == null)
                throw new InvalidOperationException("The dictionary is empty.");

            return node.Key;
        }
    }

    // The item that has the largest key that is not after the key (the smallest key that is not before it): false if there is none.
    public Boolean TryGetFloor(TKey key, out TKey foundKey, out TValue value)
        => __Found(__tree.Floor(key), out foundKey, out value);

    public Boolean TryGetCeiling(TKey key, out TKey foundKey, out TValue value)
        => __Found(__tree.Ceiling(key), out foundKey, out value);

    IEnumerator IEnumerable.GetEnumerator() => new ObjectEnumerator<KeyValuePair<TKey, TValue>>(((IEnumerable<KeyValuePair<TKey, TValue>>)this).GetEnumerator());

    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
    {
        AvlNode<TKey, TValue>[] nodes = __tree.Nodes();
        KeyValuePair<TKey, TValue>[] pairs = new KeyValuePair<TKey, TValue>[nodes.Length];

        for (Int32 i = 0; i < nodes.Length; i++)
            pairs[i] = new KeyValuePair<TKey, TValue>(nodes[i].Key, nodes[i].Value);

        return new ArrayEnumerator<KeyValuePair<TKey, TValue>>(pairs);
    }

    private Boolean __Found(AvlNode<TKey, TValue> node, out TKey key, out TValue value)
    {
        if (node == null)
        {
            key = __defaultKey;
            value = __defaultValue;
            return false;
        }

        key = node.Key;
        value = node.Value;
        return true;
    }

    private AvlTree<TKey, TValue> __tree;
    private TKey __defaultKey;
    private TValue __defaultValue;
}

////////// ////////// ////////// ////////// //////////

// A set of items that are different, in order (the order of the comparer that is given to the constructor, or the default order of
// the type). Add, Remove and Contains take a time of log(n).
public class SortedSet<T> : ISet<T>, IEnumerable
{
    public SortedSet() : this(Comparer<T>.Default)
    {
    }

    public SortedSet(IComparer<T> comparer)
    {
        __comparer = comparer;
        __tree = new AvlTree<T, Boolean>(comparer);
    }

    public SortedSet(IEnumerable<T> items) : this(Comparer<T>.Default)
    {
        UnionWith(items);
    }

    public Int32 Count => __tree.Count;

    // Adds the item, returns false if the set has it.
    public Boolean Add(T item) => __tree.Insert(item, true, false);

    public Boolean Contains(T item) => __tree.Find(item) != null;

    public Boolean Remove(T item) => __tree.Remove(item);

    public Void Clear()
    {
        __tree.Clear();
    }

    // The smallest (largest) item; InvalidOperationException when the set is empty.
    public T Min
    {
        get
        {
            AvlNode<T, Boolean> node = __tree.Smallest();
            if (node == null)
                throw new InvalidOperationException("The set is empty.");

            return node.Key;
        }
    }

    public T Max
    {
        get
        {
            AvlNode<T, Boolean> node = __tree.Largest();
            if (node == null)
                throw new InvalidOperationException("The set is empty.");

            return node.Key;
        }
    }

    // The largest item that is not after the item (the smallest item that is not before it): false if there is none.
    public Boolean TryGetFloor(T item, out T found)
    {
        AvlNode<T, Boolean> node = __tree.Floor(item);
        found = node == null? __default : node.Key;
        return node != null;
    }

    public Boolean TryGetCeiling(T item, out T found)
    {
        AvlNode<T, Boolean> node = __tree.Ceiling(item);
        found = node == null? __default : node.Key;
        return node != null;
    }

    public Void UnionWith(IEnumerable<T> other)
    {
        IEnumerator<T> enumerator = other.GetEnumerator();
        while (enumerator.MoveNext())
            Add(enumerator.Current);
    }

    public Void IntersectWith(IEnumerable<T> other)
    {
        SortedSet<T> keep = new SortedSet<T>(__comparer);
        keep.UnionWith(other);

        T[] items = ToArray();
        for (Int32 i = 0; i < items.Length; i++)
        {
            if (!keep.Contains(items[i]))
                Remove(items[i]);
        }
    }

    public Void ExceptWith(IEnumerable<T> other)
    {
        IEnumerator<T> enumerator = other.GetEnumerator();
        while (enumerator.MoveNext())
            Remove(enumerator.Current);
    }

    // The set has the items that only one of the set and the collection has.
    public Void SymmetricExceptWith(IEnumerable<T> other)
    {
        SortedSet<T> items = new SortedSet<T>(__comparer);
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
        SortedSet<T> items = new SortedSet<T>(__comparer);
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
        SortedSet<T> items = new SortedSet<T>(__comparer);
        items.UnionWith(other);

        return items.Count == Count && IsSupersetOf(items);
    }

    // The items, in order.
    public T[] ToArray()
    {
        AvlNode<T, Boolean>[] nodes = __tree.Nodes();
        T[] array = new T[nodes.Length];

        for (Int32 i = 0; i < nodes.Length; i++)
            array[i] = nodes[i].Key;

        return array;
    }

    IEnumerator IEnumerable.GetEnumerator() => new ObjectEnumerator<T>(((IEnumerable<T>)this).GetEnumerator());

    public IEnumerator<T> GetEnumerator() => new ArrayEnumerator<T>(ToArray());

    private AvlTree<T, Boolean> __tree;
    private IComparer<T> __comparer;
    private T __default;
}
