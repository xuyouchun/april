// The inline arrays: Int32[4], Int32 buf[4]. The compiler makes the type of a length from this struct: Int32[4] is InlineArray<Int32, 4>, where the 4 is
// a type, the type of the constant 4 (one for each value), so the type is the same in all the assemblies as Tuple<Int32, Int32> is, and it is made
// when a program runs. The code is written once: N is the constant of each instance (the three back ends make it from the mapping
// of the generic params of the instance), and the size of the struct is N times the size of the item (the runtime repeats the field).

public struct InlineArray<T, Int32 N> : InlineArray, Collections.IEnumerable<T> where N >= 0 && N <= 1048576
{
    private T __apItem;

    // The length: a constant.
    public Int32 Length { get { return N; } }

    // The reference of the item, checked.
    public ref T this[Int32 index]
    {
        get
        {
            if (index < 0 || index >= N)
                throw new OutOfRangeException();

            return ref Ptr.AddressOfAny(ref this.__apItem).RefAt<T>(index);
        }
    }

    // A span on the items (it keeps nothing alive).
    public Span<T> AsSpan()
    {
        return new Span<T>(Ptr.AddressOfAny(ref this.__apItem), N);
    }

    // The variable is passed to a Span (Sum(buf)): the operators take it by ref, so that the span is on the items and not on a copy.
    public static implicit operator Span<T>(ref InlineArray<T, N> self)
    {
        return new Span<T>(Ptr.AddressOfAny(ref self.__apItem), N);
    }

    public static implicit operator ReadOnlySpan<T>(ref InlineArray<T, N> self)
    {
        return new ReadOnlySpan<T>(Ptr.AddressOfAny(ref self.__apItem), N);
    }

    public SpanEnumerator<T> GetEnumerator()
    {
        return new Span<T>(Ptr.AddressOfAny(ref this.__apItem), N).GetEnumerator();
    }

    // The items for LINQ (from x in buf where ...): the interface is used by the value that is boxed, so the query reads a copy of the items.
    Collections.IEnumerator<T> Collections.IEnumerable<T>.GetEnumerator()
    {
        return new Collections.ArrayEnumerator<T>(this.ToArray());
    }

    public Void CopyTo(Span<T> destination)
    {
        new Span<T>(Ptr.AddressOfAny(ref this.__apItem), N).CopyTo(destination);
    }

    public Void Fill(T value)
    {
        new Span<T>(Ptr.AddressOfAny(ref this.__apItem), N).Fill(value);
    }

    public Void Clear()
    {
        new Span<T>(Ptr.AddressOfAny(ref this.__apItem), N).Clear();
    }

    public T[] ToArray()
    {
        return new Span<T>(Ptr.AddressOfAny(ref this.__apItem), N).ToArray();
    }

    // More than one dimension: Int32[4][8] is InlineArray<InlineArray<Int32, 8>, 4>. The numbers are constants of each instance.

    // The number of the dimensions.
    public Int32 Rank { get { return Ptr.RankOf<InlineArray<T, N>>(); } }

    // The number of the items of the last dimension of all the dimensions.
    public Int32 TotalLength { get { return Ptr.TotalOf<InlineArray<T, N>>(); } }

    // The length of a dimension: 0 is the length of the array, 1 the length of its items.
    public Int32 GetLength(Int32 dimension)
    {
        if (dimension == 0) return Ptr.DimensionOf<InlineArray<T, N>>(0);
        if (dimension == 1 && Ptr.RankOf<InlineArray<T, N>>() > 1) return Ptr.DimensionOf<InlineArray<T, N>>(1);
        if (dimension == 2 && Ptr.RankOf<InlineArray<T, N>>() > 2) return Ptr.DimensionOf<InlineArray<T, N>>(2);
        if (dimension == 3 && Ptr.RankOf<InlineArray<T, N>>() > 3) return Ptr.DimensionOf<InlineArray<T, N>>(3);
        if (dimension == 4 && Ptr.RankOf<InlineArray<T, N>>() > 4) return Ptr.DimensionOf<InlineArray<T, N>>(4);
        if (dimension == 5 && Ptr.RankOf<InlineArray<T, N>>() > 5) return Ptr.DimensionOf<InlineArray<T, N>>(5);
        if (dimension == 6 && Ptr.RankOf<InlineArray<T, N>>() > 6) return Ptr.DimensionOf<InlineArray<T, N>>(6);
        if (dimension == 7 && Ptr.RankOf<InlineArray<T, N>>() > 7) return Ptr.DimensionOf<InlineArray<T, N>>(7);
        throw new OutOfRangeException();
    }

    // All the items of the last dimension, row after row (E is the type of them: m.AsFlatSpan<Int32>()).
    public Span<E> AsFlatSpan<E>()
    {
        return new Span<E>(Ptr.AddressOfAny(ref this.__apItem), Ptr.TotalOf<InlineArray<T, N>>());
    }

    public E[] ToFlatArray<E>()
    {
        return new Span<E>(Ptr.AddressOfAny(ref this.__apItem), Ptr.TotalOf<InlineArray<T, N>>()).ToArray();
    }

    // The conversions from arrays are made by the compiler: it makes a zero value of the type and calls one of these two, that copy the items (the
    // items that are not given stay zero).

    // The items one after the other (E is the type of the items of the first dimension, or of the last one: the memory is the same).
    internal Void ApAssign<E>(E[] values)
    {
        Ptr p = Ptr.AddressOfAny(ref this.__apItem);
        Int64 sizeOfItem = p.ElementAt<T>(1) - p;
        Int64 sizeOfValue = p.ElementAt<E>(1) - p;

        if ((Int64)values.Length * sizeOfValue > N * sizeOfItem)
            throw new OutOfRangeException();

        for (Int32 k = 0; k < values.Length; k++)
            p.RefAt<E>(k) = values[k];
    }

    // An array of arrays for the rows of two dimensions (Int32[2][3] from Int32[][]): row k of the array is the row k of the items.
    internal Void ApAssignRows<E>(E[][] rows)
    {
        if (rows.Length > N)
            throw new OutOfRangeException();

        Ptr p = Ptr.AddressOfAny(ref this.__apItem);
        Int64 sizeOfLeaf = p.ElementAt<E>(1) - p;
        Int64 perRow = sizeOfLeaf == 0? 0 : (p.ElementAt<T>(1) - p) / sizeOfLeaf;

        for (Int32 k = 0; k < rows.Length; k++)
        {
            E[] row = rows[k];
            if (row == null)
                continue;

            if (row.Length > perRow)
                throw new OutOfRangeException();

            Ptr q = Ptr.AddressOfAny(ref p.RefAt<T>(k));
            for (Int32 j = 0; j < row.Length; j++)
                q.RefAt<E>(j) = row[j];
        }
    }
}
