/*
 *  System.dll
 *
 *  LinkedList<T>: a list of nodes that are linked to the one before and to the one after.
 */

namespace Collections;

////////// ////////// ////////// ////////// //////////

// A node of a linked list: it has its value and its place in the list.
public class LinkedListNode<T>
{
    public LinkedListNode(T value)
    {
        __value = value;
    }

    // The value of the node.
    public T Value
    {
        get => __value;
        set { __value = value; }
    }

    // The node after this one, null for the last one (and for a node that is not in a list).
    public LinkedListNode<T> Next => __list == null || Utilities.ObjectUtility.ReferenceEquals(__next, __list.__first)? null : __next;

    // The node before this one, null for the first one.
    public LinkedListNode<T> Previous => __list == null || Utilities.ObjectUtility.ReferenceEquals(this, __list.__first)? null : __previous;

    // The list that has the node, null when it is in no one.
    public LinkedList<T> List => __list;

    private T __value;
    public LinkedListNode<T> __next;
    public LinkedListNode<T> __previous;
    public LinkedList<T> __list;
}

////////// ////////// ////////// ////////// //////////

// A list of items that are added and removed at any place in a constant time (when the node is known); an item is found by
// walking the list. It is a ring inside, the first node is after the last one.
public class LinkedList<T> : IReadOnlyCollection<T>, IEnumerable
{
    public LinkedList()
    {
    }

    public LinkedList(IEnumerable<T> items)
    {
        IEnumerator<T> enumerator = items.GetEnumerator();
        while (enumerator.MoveNext())
            AddLast(enumerator.Current);
    }

    public Int32 Count => __count;

    public LinkedListNode<T> First => __first;

    public LinkedListNode<T> Last => __first == null? null : __first.__previous;

    // Adds the value at the start (the end); returns its node.
    public LinkedListNode<T> AddFirst(T value)
    {
        LinkedListNode<T> node = new LinkedListNode<T>(value);
        __AddFirst(node);
        return node;
    }

    public Void AddFirst(LinkedListNode<T> node)
    {
        __AddFirst(node);
    }

    public LinkedListNode<T> AddLast(T value)
    {
        LinkedListNode<T> node = new LinkedListNode<T>(value);
        __AddLast(node);
        return node;
    }

    public Void AddLast(LinkedListNode<T> node)
    {
        __AddLast(node);
    }

    // Adds the value before (after) the node of the list.
    public LinkedListNode<T> AddBefore(LinkedListNode<T> node, T value)
    {
        LinkedListNode<T> added = new LinkedListNode<T>(value);
        __AddBefore(node, added);
        return added;
    }

    public Void AddBefore(LinkedListNode<T> node, LinkedListNode<T> added)
    {
        __AddBefore(node, added);
    }

    public LinkedListNode<T> AddAfter(LinkedListNode<T> node, T value)
    {
        LinkedListNode<T> added = new LinkedListNode<T>(value);
        __AddAfter(node, added);
        return added;
    }

    public Void AddAfter(LinkedListNode<T> node, LinkedListNode<T> added)
    {
        __AddAfter(node, added);
    }

    // Removes the node of the list.
    public Void Remove(LinkedListNode<T> node)
    {
        __Unlink(node);
    }

    private Void __Unlink(LinkedListNode<T> node)
    {
        __ValidateMember(node);

        if (Utilities.ObjectUtility.ReferenceEquals(node.__next, node))
        {
            __first = null;
        }
        else
        {
            node.__next.__previous = node.__previous;
            node.__previous.__next = node.__next;

            if (Utilities.ObjectUtility.ReferenceEquals(__first, node))
                __first = node.__next;
        }

        node.__next = null;
        node.__previous = null;
        node.__list = null;
        __count--;
    }

    // Removes the first node that has the value, returns false if there is none.
    public Boolean Remove(T value)
    {
        LinkedListNode<T> node = Find(value);
        if (node == null)
            return false;

        __Unlink(node);
        return true;
    }

    public Void RemoveFirst()
    {
        if (__first == null)
            throw new InvalidOperationException("The list is empty.");

        __Unlink(__first);
    }

    public Void RemoveLast()
    {
        if (__first == null)
            throw new InvalidOperationException("The list is empty.");

        __Unlink(__first.__previous);
    }

    public Void Clear()
    {
        while (__first != null)
            __Unlink(__first);
    }

    // The first (last) node that has the value, null if there is none.
    public LinkedListNode<T> Find(T value)
    {
        IEqualityComparer<T> comparer = EqualityComparer<T>.Default;
        LinkedListNode<T> node = __first;

        for (Int32 i = 0; i < __count; i++)
        {
            if (comparer.Equals(node.Value, value))
                return node;

            node = node.__next;
        }

        return null;
    }

    public LinkedListNode<T> FindLast(T value)
    {
        IEqualityComparer<T> comparer = EqualityComparer<T>.Default;
        LinkedListNode<T> node = Last;

        for (Int32 i = 0; i < __count; i++)
        {
            if (comparer.Equals(node.Value, value))
                return node;

            node = node.__previous;
        }

        return null;
    }

    public Boolean Contains(T value) => Find(value) != null;

    // The values, in the order of the list.
    public T[] ToArray()
    {
        T[] array = new T[__count];
        LinkedListNode<T> node = __first;

        for (Int32 i = 0; i < __count; i++)
        {
            array[i] = node.Value;
            node = node.__next;
        }

        return array;
    }

    IEnumerator IEnumerable.GetEnumerator() => new ObjectEnumerator<T>(((IEnumerable<T>)this).GetEnumerator());

    public IEnumerator<T> GetEnumerator() => new ArrayEnumerator<T>(ToArray());

    private Void __AddFirst(LinkedListNode<T> node)
    {
        __Validate(node);

        if (__first == null)
            __InsertEmpty(node);
        else
            __InsertBefore(__first, node);

        __first = node;
    }

    private Void __AddLast(LinkedListNode<T> node)
    {
        __Validate(node);

        if (__first == null)
            __InsertEmpty(node);
        else
            __InsertBefore(__first, node);
    }

    private Void __AddBefore(LinkedListNode<T> node, LinkedListNode<T> added)
    {
        __ValidateMember(node);
        __Validate(added);

        __InsertBefore(node, added);

        if (Utilities.ObjectUtility.ReferenceEquals(node, __first))
            __first = added;
    }

    private Void __AddAfter(LinkedListNode<T> node, LinkedListNode<T> added)
    {
        __ValidateMember(node);
        __Validate(added);

        __InsertBefore(node.__next, added);
    }

    private Void __Validate(LinkedListNode<T> node)
    {
        if (node == null)
            throw new ArgumentException();

        if (node.__list != null)
            throw new InvalidOperationException("The node is in a list.");
    }

    private Void __ValidateMember(LinkedListNode<T> node)
    {
        if (node == null)
            throw new ArgumentException();

        if (!Utilities.ObjectUtility.ReferenceEquals(node.__list, this))
            throw new InvalidOperationException("The node is not in this list.");
    }

    private Void __InsertEmpty(LinkedListNode<T> node)
    {
        node.__next = node;
        node.__previous = node;
        node.__list = this;
        __first = node;
        __count++;
    }

    // The node is put before the other one (that is in the list).
    private Void __InsertBefore(LinkedListNode<T> other, LinkedListNode<T> node)
    {
        node.__next = other;
        node.__previous = other.__previous;
        other.__previous.__next = node;
        other.__previous = node;
        node.__list = this;
        __count++;
    }

    public LinkedListNode<T> __first;
    private Int32 __count;
}
