/*
 *  System.dll
 *
 *  Span<T> and ReadOnlySpan<T>: a window on the items of an array, or on a memory that is not an array (an inline array,
 *  NativeMemory).
 */

////////// ////////// ////////// ////////// //////////

// A range of the items of an array, that is not a copy of them: a change of an item of the span is a change of the array,
// and a slice of the span is a window on the same items. The span keeps the array alive. A span is a value (4 fields):
// it is cheap to pass, and to slice.
//
// A span can be over a memory that is not an array too: new Span<T>(pointer, length), the span of an inline array (buf.AsSpan()).
// Then the span does not keep anything alive: the memory (the object that has the inline array, the method that has it as a local
// variable, the native memory) must live while the span is used. The items of such a span are values that have no reference.
public struct Span<T>
{
    // The span of all the items of the array; a null array is an empty span.
    public Span(T[] array)
    {
        __array = array;
        __start = 0;
        __length = array == null ? 0 : array.Length;
        __address = 0;
    }

    // The span of the items of the length from the start of the array.
    public Span(T[] array, Int32 start, Int32 length)
    {
        if (array == null)
        {
            if (start != 0 || length != 0)
                throw new OutOfRangeException();
        }
        else if (start < 0 || length < 0 || start > array.Length - length)
        {
            throw new OutOfRangeException();
        }

        __array = array;
        __start = start;
        __length = length;
        __address = 0;
    }

    // The span of the items of the length that are at the address (a memory that is not an array: the items must have no reference,
    // and the memory must live while the span is used; there is no check of the address).
    public Span(Ptr pointer, Int32 length)
    {
        if (length < 0)
            throw new OutOfRangeException();

        __array = null;
        __start = 0;
        __length = length;
        __address = length == 0 ? 0 : pointer.ToInt64();
    }

    // The span that has no items.
    public static Span<T> Empty => new Span<T>(default(T[]));

    // The array, and the index of the first item: for the spans that copy from or to this one. (A span that is not over an array
    // gives a copy of the items, that is not written back.)
    internal T[] Items => __address != 0 ? ToArray() : __array;

    internal Int32 Offset => __address != 0 ? 0 : __start;

    // Whether the span is over a memory that is not an array.
    internal Boolean IsPointer => __address != 0;

    internal Int64 Address => __address;

    // The number of the items.
    public Int32 Length => __length;

    public Boolean IsEmpty => __length == 0;

    // The item at the index (a reference to it: it is read, assigned, changed, and passed as a ref): an OutOfRangeException when
    // the index is not in the span.
    public ref T this[Int32 index]
    {
        get
        {
            if (index < 0 || index >= __length)
                throw new OutOfRangeException();

            return ref __At(index);
        }
    }

    // The span of the items from the start to the end of this one.
    public Span<T> Slice(Int32 start) => Slice(start, __length - start);

    // The span of the items of the length from the start.
    public Span<T> Slice(Int32 start, Int32 length)
    {
        if (start < 0 || length < 0 || start > __length - length)
            throw new OutOfRangeException();

        if (__address != 0)
            return new Span<T>(Ptr.FromInt64(__address).ElementAt<T>(start), length);

        return new Span<T>(__array, __start + start, length);
    }

    // The span of the items that a range tells: span[1..3].
    public Span<T> this[Range range]
    {
        get
        {
            Int32 offset, count;
            range.GetOffsetAndLength(__length, out offset, out count);

            return Slice(offset, count);
        }
    }

    // A new array with the items.
    public T[] ToArray()
    {
        T[] items = new T[__length];

        for (Int32 k = 0; k < __length; k++)
            items[k] = __At(k);

        return items;
    }

    // Copies the items to the destination, that must have room for all of them (an OutOfRangeException).
    // The spans can overlap: the items are the ones that the source had.
    public Void CopyTo(Span<T> destination)
    {
        if (destination.Length < __length)
            throw new OutOfRangeException();

        __CopyTo(destination);
    }

    // Copies the items when the destination has room for them; returns whether it did.
    public Boolean TryCopyTo(Span<T> destination)
    {
        if (destination.Length < __length)
            return false;

        __CopyTo(destination);
        return true;
    }

    // Sets all the items to the value.
    public Void Fill(T value)
    {
        for (Int32 k = 0; k < __length; k++)
            __At(k) = value;
    }

    // Sets all the items to the default value of the type.
    public Void Clear()
    {
        T zero = default(T);

        for (Int32 k = 0; k < __length; k++)
            __At(k) = zero;
    }

    // The items, in the order, for foreach.
    public SpanEnumerator<T> GetEnumerator() => new SpanEnumerator<T>(__array, __start, __length, __address);

    public static implicit operator Span<T>(T[] array) => new Span<T>(array);

    public static implicit operator ReadOnlySpan<T>(Span<T> span) => new ReadOnlySpan<T>(span.__array, span.__start, span.__length, span.__address);

    // The address of an item (a reference to the item).
    private ref T __At(Int32 index)
    {
        if (__address != 0)
            return ref Ptr.FromInt64(__address).RefAt<T>(index);

        return ref __array[__start + index];
    }

    private Void __CopyTo(Span<T> destination)
    {
        // The items are copied from the end when the destination is after the source in the same memory.
        Boolean backward = false;

        if (__address != 0)
        {
            backward = destination.__address > __address;
        }
        else if (destination.__address == 0)
        {
            backward = Utilities.ObjectUtility.ReferenceEquals(__array, destination.__array) && destination.__start > __start;
        }

        if (backward)
        {
            for (Int32 k = __length - 1; k >= 0; k--)
                destination.__At(k) = __At(k);
        }
        else
        {
            for (Int32 k = 0; k < __length; k++)
                destination.__At(k) = __At(k);
        }
    }

    private T[] __array;

    private Int32 __start;

    private Int32 __length;

    private Int64 __address;
}

////////// ////////// ////////// ////////// //////////

// A span whose items cannot be changed by it (the array can be changed by others).
public struct ReadOnlySpan<T>
{
    public ReadOnlySpan(T[] array)
    {
        __array = array;
        __start = 0;
        __length = array == null ? 0 : array.Length;
        __address = 0;
    }

    public ReadOnlySpan(T[] array, Int32 start, Int32 length)
    {
        if (array == null)
        {
            if (start != 0 || length != 0)
                throw new OutOfRangeException();
        }
        else if (start < 0 || length < 0 || start > array.Length - length)
        {
            throw new OutOfRangeException();
        }

        __array = array;
        __start = start;
        __length = length;
        __address = 0;
    }

    // The span of the items that are at the address (see Span<T>).
    public ReadOnlySpan(Ptr pointer, Int32 length)
    {
        if (length < 0)
            throw new OutOfRangeException();

        __array = null;
        __start = 0;
        __length = length;
        __address = length == 0 ? 0 : pointer.ToInt64();
    }

    internal ReadOnlySpan(T[] array, Int32 start, Int32 length, Int64 address)
    {
        __array = array;
        __start = start;
        __length = length;
        __address = address;
    }

    public static ReadOnlySpan<T> Empty => new ReadOnlySpan<T>(default(T[]));

    internal T[] Items => __address != 0 ? ToArray() : __array;

    internal Int32 Offset => __address != 0 ? 0 : __start;

    internal Boolean IsPointer => __address != 0;

    public Int32 Length => __length;

    public Boolean IsEmpty => __length == 0;

    public T this[Int32 index]
    {
        get
        {
            if (index < 0 || index >= __length)
                throw new OutOfRangeException();

            return __At(index);
        }
    }

    public ReadOnlySpan<T> Slice(Int32 start) => Slice(start, __length - start);

    public ReadOnlySpan<T> Slice(Int32 start, Int32 length)
    {
        if (start < 0 || length < 0 || start > __length - length)
            throw new OutOfRangeException();

        if (__address != 0)
            return new ReadOnlySpan<T>(Ptr.FromInt64(__address).ElementAt<T>(start), length);

        return new ReadOnlySpan<T>(__array, __start + start, length);
    }

    // The span of the items that a range tells: span[1..3].
    public ReadOnlySpan<T> this[Range range]
    {
        get
        {
            Int32 offset, count;
            range.GetOffsetAndLength(__length, out offset, out count);

            return Slice(offset, count);
        }
    }

    public T[] ToArray()
    {
        T[] items = new T[__length];

        for (Int32 k = 0; k < __length; k++)
            items[k] = __At(k);

        return items;
    }

    public Void CopyTo(Span<T> destination)
    {
        if (destination.Length < __length)
            throw new OutOfRangeException();

        __CopyTo(destination);
    }

    public Boolean TryCopyTo(Span<T> destination)
    {
        if (destination.Length < __length)
            return false;

        __CopyTo(destination);
        return true;
    }

    public SpanEnumerator<T> GetEnumerator() => new SpanEnumerator<T>(__array, __start, __length, __address);

    public static implicit operator ReadOnlySpan<T>(T[] array) => new ReadOnlySpan<T>(array);

    private T __At(Int32 index)
    {
        if (__address != 0)
            return Ptr.FromInt64(__address).RefAt<T>(index);

        return __array[__start + index];
    }

    private Void __CopyTo(Span<T> destination)
    {
        Boolean backward = false;

        if (__address != 0)
        {
            backward = destination.Address > __address;
        }
        else if (!destination.IsPointer)
        {
            backward = Utilities.ObjectUtility.ReferenceEquals(__array, destination.Items) && destination.Offset > __start;
        }

        if (backward)
        {
            for (Int32 k = __length - 1; k >= 0; k--)
                destination[k] = __At(k);
        }
        else
        {
            for (Int32 k = 0; k < __length; k++)
                destination[k] = __At(k);
        }
    }

    private T[] __array;

    private Int32 __start;

    private Int32 __length;

    private Int64 __address;
}

////////// ////////// ////////// ////////// //////////

// The enumerator of the items of a span (foreach): a value, the items are not copied.
public struct SpanEnumerator<T>
{
    public SpanEnumerator(T[] array, Int32 start, Int32 length)
    {
        __array = array;
        __next = start;
        __end = start + length;
        __address = 0;
    }

    internal SpanEnumerator(T[] array, Int32 start, Int32 length, Int64 address)
    {
        __array = array;
        __next = start;
        __end = start + length;
        __address = address;
    }

    // Goes to the next item; returns false at the end.
    public Boolean MoveNext()
    {
        if (__next >= __end)
            return false;

        if (__address != 0)
            __current = Ptr.FromInt64(__address).RefAt<T>(__next);
        else
            __current = __array[__next];

        __next++;
        return true;
    }

    public T Current => __current;

    private T[] __array;

    private Int32 __next;

    private Int32 __end;

    private Int64 __address;

    private T __current;
}
