/*
 *  System.dll
 *
 *  Memory<T>, ReadOnlyMemory<T>, ArrayPool<T>, Buffer: a range of the items of an array that can be kept (a field, a captured variable),
 *  the arrays that are used again, the bytes of the arrays.
 */

////////// ////////// ////////// ////////// //////////

// A range of the items of an array (like Span<T>, that can be a field of a class): Span gives the span of the range.
public struct Memory<T>
{
    public Memory(T[] array)
    {
        __array = array;
        __start = 0;
        __length = array == null? 0 : array.Length;
    }

    public Memory(T[] array, Int32 start, Int32 length)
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
    }

    public static Memory<T> Empty => new Memory<T>(default(T[]));

    public Int32 Length => __length;

    public Boolean IsEmpty => __length == 0;

    public Span<T> Span => new Span<T>(__array, __start, __length);

    public Memory<T> Slice(Int32 start) => Slice(start, __length - start);

    public Memory<T> Slice(Int32 start, Int32 length)
    {
        if (start < 0 || length < 0 || start > __length - length)
            throw new OutOfRangeException();

        return new Memory<T>(__array, __start + start, length);
    }

    public T[] ToArray() => Span.ToArray();

    public Void CopyTo(Memory<T> destination) => Span.CopyTo(destination.Span);

    public static implicit operator Memory<T>(T[] array) => new Memory<T>(array);

    public static implicit operator ReadOnlyMemory<T>(Memory<T> memory) => new ReadOnlyMemory<T>(memory.__array, memory.__start, memory.__length);

    private T[] __array;
    private Int32 __start;
    private Int32 __length;
}

public struct ReadOnlyMemory<T>
{
    public ReadOnlyMemory(T[] array)
    {
        __array = array;
        __start = 0;
        __length = array == null? 0 : array.Length;
    }

    public ReadOnlyMemory(T[] array, Int32 start, Int32 length)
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
    }

    public Int32 Length => __length;

    public Boolean IsEmpty => __length == 0;

    public ReadOnlySpan<T> Span => new ReadOnlySpan<T>(__array, __start, __length);

    public ReadOnlyMemory<T> Slice(Int32 start, Int32 length)
    {
        if (start < 0 || length < 0 || start > __length - length)
            throw new OutOfRangeException();

        return new ReadOnlyMemory<T>(__array, __start + start, length);
    }

    public T[] ToArray() => Span.ToArray();

    public static implicit operator ReadOnlyMemory<T>(T[] array) => new ReadOnlyMemory<T>(array);

    private T[] __array;
    private Int32 __start;
    private Int32 __length;
}

////////// ////////// ////////// ////////// //////////

// Arrays that are used again: Rent gives an array of the length (or longer: a power of 2), Return gives it back to be rented again. An
// array that was returned must not be used. The pool of a type is Shared; it keeps up to 8 arrays of each size.
public class ArrayPool<T>
{
    public static ArrayPool<T> Shared
    {
        get
        {
            if (__shared == null)
                __shared = new ArrayPool<T>();

            return __shared;
        }
    }

    public T[] Rent(Int32 minimumLength)
    {
        if (minimumLength < 0)
            throw new OutOfRangeException();

        Int32 size = 16;
        while (size < minimumLength)
            size = size * 2;

        lock (__lock)
        {
            Int32 bucket = __BucketOf(size);
            Collections.Stack<T[]> stack = __buckets[bucket];

            if (stack != null && stack.Count > 0)
                return stack.Pop();
        }

        return new T[size];
    }

    // The array is given back (cleared when clearArray: the items that it has are not seen by the next one that rents it).
    public Void Return(T[] array, Boolean clearArray)
    {
        if (array == null)
            throw new ArgumentException();

        Int32 size = array.Length;
        if (size < 16 || (size & (size - 1)) != 0)
            return;

        if (clearArray)
            new Span<T>(array).Clear();

        lock (__lock)
        {
            Int32 bucket = __BucketOf(size);
            if (__buckets[bucket] == null)
                __buckets[bucket] = new Collections.Stack<T[]>();

            if (__buckets[bucket].Count < 8)
                __buckets[bucket].Push(array);
        }
    }

    public Void Return(T[] array) => Return(array, false);

    private static Int32 __BucketOf(Int32 size)
    {
        Int32 bucket = 0;
        while ((1 << bucket) < size)
            bucket++;

        return bucket;
    }

    private Object __lock = new Object();
    private Collections.Stack<T[]>[] __buckets = new Collections.Stack<T[]>[32];
    private static ArrayPool<T>? __shared;
}

////////// ////////// ////////// ////////// //////////

// The bytes of the arrays of numbers (the arrays of the types that are numbers, Char and Boolean).
public static class Buffer
{
    // The number of the bytes of the array.
    public static Int32 ByteLength(Array array)
    {
        if (array == null)
            throw new ArgumentException();

        return array.Length * __SizeOf(array);
    }

    // Copies the bytes of a range of an array to a range of another one (the offsets and the count are in bytes; the ranges of the
    // same array can overlap).
    public static Void BlockCopy(Array source, Int32 sourceOffset, Array destination, Int32 destinationOffset, Int32 count)
    {
        if (source == null || destination == null)
            throw new ArgumentException();

        if (sourceOffset < 0 || destinationOffset < 0 || count < 0 || sourceOffset > ByteLength(source) - count
                || destinationOffset > ByteLength(destination) - count)
            throw new OutOfRangeException();

        UInt8[] bytes = __ToBytes(source, sourceOffset, count);
        __FromBytes(destination, destinationOffset, bytes);
    }

    private static Int32 __SizeOf(Array array)
    {
        Object o = array;

        if (o is UInt8[] || o is Int8[] || o is Boolean[])
            return 1;

        if (o is Int16[] || o is UInt16[] || o is Char[])
            return 2;

        if (o is Int32[] || o is UInt32[] || o is Single[])
            return 4;

        if (o is Int64[] || o is UInt64[] || o is Double[])
            return 8;

        throw new ArgumentException();
    }

    // The bytes of a range (in bytes) of an array.
    private static UInt8[] __ToBytes(Array array, Int32 offset, Int32 count)
    {
        Int32 size = __SizeOf(array);
        Int32 first = offset / size, last = (offset + count + size - 1) / size;
        UInt8[] all = new UInt8[(last - first) * size];

        Object o = array;

        for (Int32 k = first; k < last; k++)
        {
            UInt8[] item;

            if (o is UInt8[])
                item = BitConverter.GetBytes(((UInt8[])o)[k]);
            else if (o is Int8[])
                item = BitConverter.GetBytes(((Int8[])o)[k]);
            else if (o is Boolean[])
                item = BitConverter.GetBytes(((Boolean[])o)[k]);
            else if (o is Int16[])
                item = BitConverter.GetBytes(((Int16[])o)[k]);
            else if (o is UInt16[])
                item = BitConverter.GetBytes(((UInt16[])o)[k]);
            else if (o is Char[])
                item = BitConverter.GetBytes(((Char[])o)[k]);
            else if (o is Int32[])
                item = BitConverter.GetBytes(((Int32[])o)[k]);
            else if (o is UInt32[])
                item = BitConverter.GetBytes(((UInt32[])o)[k]);
            else if (o is Single[])
                item = BitConverter.GetBytes(((Single[])o)[k]);
            else if (o is Int64[])
                item = BitConverter.GetBytes(((Int64[])o)[k]);
            else if (o is UInt64[])
                item = BitConverter.GetBytes(((UInt64[])o)[k]);
            else
                item = BitConverter.GetBytes(((Double[])o)[k]);

            for (Int32 j = 0; j < size; j++)
                all[(k - first) * size + j] = item[j];
        }

        UInt8[] result = new UInt8[count];
        Int32 skip = offset - first * size;
        for (Int32 k = 0; k < count; k++)
            result[k] = all[skip + k];

        return result;
    }

    // Writes the bytes at the offset (in bytes) of an array: the items that are partly written keep the bytes that are not.
    private static Void __FromBytes(Array array, Int32 offset, UInt8[] bytes)
    {
        Int32 size = __SizeOf(array);
        Int32 count = bytes.Length;
        if (count == 0)
            return;

        Int32 first = offset / size, last = (offset + count + size - 1) / size;
        UInt8[] all = __ToBytes(array, first * size, (last - first) * size);

        Int32 skip = offset - first * size;
        for (Int32 k = 0; k < count; k++)
            all[skip + k] = bytes[k];

        Object o = array;

        for (Int32 k = first; k < last; k++)
        {
            Int32 at = (k - first) * size;

            if (o is UInt8[])
                ((UInt8[])o)[k] = all[at];
            else if (o is Int8[])
                ((Int8[])o)[k] = (Int8)all[at];
            else if (o is Boolean[])
                ((Boolean[])o)[k] = all[at] != 0;
            else if (o is Int16[])
                ((Int16[])o)[k] = BitConverter.ToInt16(all, at);
            else if (o is UInt16[])
                ((UInt16[])o)[k] = BitConverter.ToUInt16(all, at);
            else if (o is Char[])
                ((Char[])o)[k] = BitConverter.ToChar(all, at);
            else if (o is Int32[])
                ((Int32[])o)[k] = BitConverter.ToInt32(all, at);
            else if (o is UInt32[])
                ((UInt32[])o)[k] = BitConverter.ToUInt32(all, at);
            else if (o is Single[])
                ((Single[])o)[k] = BitConverter.ToSingle(all, at);
            else if (o is Int64[])
                ((Int64[])o)[k] = BitConverter.ToInt64(all, at);
            else if (o is UInt64[])
                ((UInt64[])o)[k] = BitConverter.ToUInt64(all, at);
            else
                ((Double[])o)[k] = BitConverter.ToDouble(all, at);
        }
    }
}
