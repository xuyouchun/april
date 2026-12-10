/*
 *  System.dll
 *
 *  PriorityQueue<TElement, TPriority>: the element that has the smallest priority comes out first.
 */

namespace Collections;

////////// ////////// ////////// ////////// //////////

// A queue of elements with priorities (a binary heap): Dequeue gives the element that has the smallest priority; the elements that
// have the same priority come out in no particular order. The priorities are ordered by the comparer that is given to the
// constructor, or by the default order of the type. Enqueue and Dequeue take a time of log(n), Peek a constant one.
public class PriorityQueue<TElement, TPriority> : IReadOnlyCollection<TElement>, IEnumerable
{
    public PriorityQueue() : this(Comparer<TPriority>.Default)
    {
    }

    public PriorityQueue(IComparer<TPriority> comparer)
    {
        __comparer = comparer;
        __elements = new TElement[4];
        __priorities = new TPriority[4];
        __count = 0;
    }

    public Int32 Count => __count;

    // Adds the element with the priority.
    public Void Enqueue(TElement element, TPriority priority)
    {
        if (__count == __elements.Length)
        {
            TElement[] elements = new TElement[__count * 2];
            TPriority[] priorities = new TPriority[__count * 2];

            for (Int32 i = 0; i < __count; i++)
            {
                elements[i] = __elements[i];
                priorities[i] = __priorities[i];
            }

            __elements = elements;
            __priorities = priorities;
        }

        // The place of the new item goes up, the parents that have a larger priority go down.
        Int32 k = __count;
        __count++;

        while (k > 0)
        {
            Int32 parent = (k - 1) / 2;
            if (__comparer.Compare(__priorities[parent], priority) <= 0)
                break;

            __elements[k] = __elements[parent];
            __priorities[k] = __priorities[parent];
            k = parent;
        }

        __elements[k] = element;
        __priorities[k] = priority;
    }

    // The element that has the smallest priority; InvalidOperationException when the queue is empty.
    public TElement Peek()
    {
        if (__count == 0)
            throw new InvalidOperationException("The queue is empty.");

        return __elements[0];
    }

    // Removes the element that has the smallest priority, and returns it.
    public TElement Dequeue()
    {
        if (__count == 0)
            throw new InvalidOperationException("The queue is empty.");

        TElement result = __elements[0];
        __RemoveRoot();

        return result;
    }

    public Boolean TryPeek(out TElement element, out TPriority priority)
    {
        if (__count == 0)
        {
            element = __defaultElement;
            priority = __defaultPriority;
            return false;
        }

        element = __elements[0];
        priority = __priorities[0];
        return true;
    }

    public Boolean TryDequeue(out TElement element, out TPriority priority)
    {
        if (!TryPeek(out element, out priority))
            return false;

        __RemoveRoot();
        return true;
    }

    // Removes all the elements.
    public Void Clear()
    {
        for (Int32 i = 0; i < __count; i++)
        {
            __elements[i] = __defaultElement;
            __priorities[i] = __defaultPriority;
        }

        __count = 0;
    }

    // The elements, in no order.
    public TElement[] ToArray()
    {
        TElement[] array = new TElement[__count];
        for (Int32 i = 0; i < __count; i++)
            array[i] = __elements[i];

        return array;
    }

    IEnumerator IEnumerable.GetEnumerator() => new ObjectEnumerator<TElement>(((IEnumerable<TElement>)this).GetEnumerator());

    public IEnumerator<TElement> GetEnumerator() => new ArrayEnumerator<TElement>(ToArray());

    private Void __RemoveRoot()
    {
        __count--;

        TElement element = __elements[__count];
        TPriority priority = __priorities[__count];
        __elements[__count] = __defaultElement;
        __priorities[__count] = __defaultPriority;

        if (__count == 0)
            return;

        // The last item is put at the root and goes down.
        Int32 k = 0;
        while (true)
        {
            Int32 child = 2 * k + 1;
            if (child >= __count)
                break;

            if (child + 1 < __count && __comparer.Compare(__priorities[child + 1], __priorities[child]) < 0)
                child++;

            if (__comparer.Compare(priority, __priorities[child]) <= 0)
                break;

            __elements[k] = __elements[child];
            __priorities[k] = __priorities[child];
            k = child;
        }

        __elements[k] = element;
        __priorities[k] = priority;
    }

    private TElement[] __elements;
    private TPriority[] __priorities;
    private Int32 __count;
    private IComparer<TPriority> __comparer;
    private TElement __defaultElement;
    private TPriority __defaultPriority;
}
