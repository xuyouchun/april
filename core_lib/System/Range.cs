/*
 *  System.dll
 *
 *  Index and Range: a[^1] is the last item, a[1..3] the items from the second to the third (the syntax is that of the language
 *  `ranges`). The compiler tells it by the types: an Index, or a Range, as the argument of an index. A type that has Length (or Count) and
 *  an indexer of Int32 takes an Index: a[i] is a[RangeHelper.Offset(i, a.Length)]. A type that has the method Slice(start, count) takes
 *  a Range. An array, a string, a List and a Span have the functions RangeHelper.At and RangeHelper.Slice.
 */

using Collections;

////////// ////////// ////////// ////////// //////////

/// <summary>A position of the items: counted from the start (3), or from the end (^3).</summary>
public struct Index : IStringable, IEquatable<Index>
{
    private Int32 __value;
    private Boolean __fromEnd;

    public Index(Int32 value, Boolean fromEnd)
    {
        if (value < 0)
            throw new ArgumentException("The index is not negative.");

        __value = value;
        __fromEnd = fromEnd;
    }

    /// <summary>The position counted from the end: the last item is 1.</summary>
    public static Index FromEnd(Int32 value) => new Index(value, true);

    /// <summary>The position counted from the start.</summary>
    public static Index FromStart(Int32 value) => new Index(value, false);

    /// <summary>The first position: 0.</summary>
    public static Index Start => new Index(0, false);

    /// <summary>The position after the last item: ^0.</summary>
    public static Index End => new Index(0, true);

    public Int32 Value => __value;

    public Boolean IsFromEnd => __fromEnd;

    /// <summary>The offset of the position in a list of the length.</summary>
    public Int32 GetOffset(Int32 length) => __fromEnd? length - __value : __value;

    public static implicit operator Index(Int32 value) => new Index(value, false);

    public Boolean Equals(Index other) => __value == other.__value && __fromEnd == other.__fromEnd;

    public Int32 GetHashCode() => __fromEnd? ~__value : __value;

    public static Boolean operator ==(Index a, Index b) => a.Equals(b);

    public static Boolean operator !=(Index a, Index b) => !a.Equals(b);

    public String ToString() => (__fromEnd? "^" : "") + __value;
}

////////// ////////// ////////// ////////// //////////

/// <summary>The items between two positions: the start is in the range, the end is not.</summary>
public struct Range : IStringable, IEquatable<Range>
{
    private Index __start;
    private Index __end;

    public Range(Index start, Index end)
    {
        __start = start;
        __end = end;
    }

    /// <summary>1..3 is Of(1, false, 3, false); ..2 is Of(0, false, 2, false); 1.. is Of(1, false, 0, true).</summary>
    public static Range Of(Int32 start, Boolean startFromEnd, Int32 end, Boolean endFromEnd)
        => new Range(new Index(start, startFromEnd), new Index(end, endFromEnd));

    /// <summary>All the items: 0..^0.</summary>
    public static Range All => new Range(Index.Start, Index.End);

    /// <summary>The items from the position to the end: 2..</summary>
    public static Range StartAt(Index start) => new Range(start, Index.End);

    /// <summary>The items before the position: ..3</summary>
    public static Range EndAt(Index end) => new Range(Index.Start, end);

    public Index Start => __start;

    public Index End => __end;

    /// <summary>The offset of the first item in a list of the length.</summary>
    /// <exception cref="OutOfRangeException">The range is not in the list.</exception>
    public Int32 GetOffset(Int32 length)
    {
        Int32 offset, count;
        GetOffsetAndLength(length, out offset, out count);

        return offset;
    }

    /// <summary>The count of the items, in a list of the length.</summary>
    /// <exception cref="OutOfRangeException">The range is not in the list.</exception>
    public Int32 GetLength(Int32 length)
    {
        Int32 offset, count;
        GetOffsetAndLength(length, out offset, out count);

        return count;
    }

    public Boolean Equals(Range other) => __start.Equals(other.__start) && __end.Equals(other.__end);

    public Int32 GetHashCode() => __start.GetHashCode() * 31 + __end.GetHashCode();

    public static Boolean operator ==(Range a, Range b) => a.Equals(b);

    public static Boolean operator !=(Range a, Range b) => !a.Equals(b);

    /// <summary>The offset of the first item, and the count of the items, in a list of the length.</summary>
    /// <exception cref="OutOfRangeException">The range is not in the list.</exception>
    public Void GetOffsetAndLength(Int32 length, out Int32 offset, out Int32 count)
    {
        Int32 start = __start.GetOffset(length);
        Int32 end = __end.GetOffset(length);

        if (start < 0 || end > length || start > end)
            throw new OutOfRangeException();

        offset = start;
        count = end - start;
    }

    public String ToString() => __start.ToString() + ".." + __end.ToString();
}

////////// ////////// ////////// ////////// //////////

/// <summary>The items of a list that an index and a range tell (a[^1], a[1..3]).</summary>
public static class RangeHelper
{
    // ^1 is FromEnd(1), 1..3 is Of(1, false, 3, false): the compiler writes these calls (a type of the code can have the name Index, or Range).
    public static Index FromEnd(Int32 value) => new Index(value, true);

    public static Range Of(Int32 start, Boolean startFromEnd, Int32 end, Boolean endFromEnd)
        => new Range(new Index(start, startFromEnd), new Index(end, endFromEnd));

    /// <summary>The offset of an index in a list of the length (the compiler writes a[RangeHelper.Offset(i, a.Length)] for a[i], i is an Index).</summary>
    public static Int32 Offset(Index index, Int32 length) => index.GetOffset(length);

    /// <summary>The offset of the first item of a range, and the count of the items, in a list of the length (for a type that has Slice(start, count)).</summary>
    public static Int32 Start(Range range, Int32 length) => range.GetOffset(length);

    public static Int32 Count(Range range, Int32 length) => range.GetLength(length);

    public static T At<T>(T[] array, Index index)
    {
        Int32 offset = index.GetOffset(array.Length);
        return array[offset];
    }

    public static Char At(String text, Index index)
    {
        Int32 offset = index.GetOffset(text.Length);
        return text[offset];
    }

    public static T At<T>(List<T> list, Index index)
    {
        Int32 offset = index.GetOffset(list.Count);
        return list[offset];
    }

    public static T At<T>(Span<T> span, Index index)
    {
        Int32 offset = index.GetOffset(span.Length);
        return span[offset];
    }

    public static T At<T>(ReadOnlySpan<T> span, Index index)
    {
        Int32 offset = index.GetOffset(span.Length);
        return span[offset];
    }

    public static Span<T> Slice<T>(Span<T> span, Range range)
    {
        Int32 offset, count;
        range.GetOffsetAndLength(span.Length, out offset, out count);

        return span.Slice(offset, count);
    }

    public static ReadOnlySpan<T> Slice<T>(ReadOnlySpan<T> span, Range range)
    {
        Int32 offset, count;
        range.GetOffsetAndLength(span.Length, out offset, out count);

        return span.Slice(offset, count);
    }

    public static T[] Slice<T>(T[] array, Range range)
    {
        Int32 offset, count;
        range.GetOffsetAndLength(array.Length, out offset, out count);

        T[] result = new T[count];
        for (Int32 k = 0; k < count; k++)
            result[k] = array[offset + k];

        return result;
    }

    public static String Slice(String text, Range range)
    {
        Int32 offset, count;
        range.GetOffsetAndLength(text.Length, out offset, out count);

        return text.Substring(offset, count);
    }

    public static List<T> Slice<T>(List<T> list, Range range)
    {
        Int32 offset, count;
        range.GetOffsetAndLength(list.Count, out offset, out count);

        List<T> result = new List<T>();
        for (Int32 k = 0; k < count; k++)
            result.Add(list[offset + k]);

        return result;
    }
}
