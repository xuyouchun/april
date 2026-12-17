/*
 *  System.dll
 *
 *  Arrays.
 */

////////// ////////// ////////// ////////// //////////

[Internal]
public abstract class Array : Object
{
    // Returns rank of array.
    public Int32 Rank { get { return Internal.Array_GetRank(this); } }

    // Returns length of array.
    public Int32 Length { get { return Internal.Array_GetLength(this); } }

    // Returns length of array at specified dimension, OutOfRangeException if the array has not
    // the dimension.
    public Int32 GetLength(Int32 dimension)
    {
        if (dimension < 0 || dimension >= this.Rank)
            throw new OutOfRangeException();

        return Internal.Array_GetLengthOfDimension(this, dimension);
    }

    public static Array<T> New<T>(Int32 length) => default(Array<T>);

    // The item of an array of one dimension: an object is itself, a value is its box.
    public Object? GetValue(Int32 index)
    {
        if (this.Rank != 1)
            throw new ArgumentException("The array has more than one dimension.");

        if (index < 0 || index >= this.Length)
            throw new OutOfRangeException();

        return Internal.Reflection_GetArrayItem(this, index);
    }

    // Sets the item of an array of one dimension: an object, or the box of a value of the type of the items.
    public Void SetValue(Object? value, Int32 index)
    {
        if (this.Rank != 1)
            throw new ArgumentException("The array has more than one dimension.");

        if (index < 0 || index >= this.Length)
            throw new OutOfRangeException();

        Internal.Reflection_SetArrayItem(this, index, value);
    }

    // An array of one dimension of the array type (Int32[]) that has the length.
    public static Array CreateInstance(Reflection.Type arrayType, Int32 length)
    {
        if (arrayType == null)
            throw new ArgumentException("arrayType");

        if (!arrayType.IsArray)
            throw new ArgumentException("The type is not an array type.");

        if (length < 0)
            throw new OutOfRangeException();

        return Internal.Reflection_NewArray(arrayType, length);
    }

    // The algorithms of the arrays are those of Collections.Algorithms, on the span of the whole array.

    public static Void Sort<T>(T[] array) where T : IComparable<T> => Collections.Algorithms.Sort<T>(new Span<T>(array));

    public static Void Sort<T>(T[] array, Comparison<T> comparison) => Collections.Algorithms.Sort<T>(new Span<T>(array), comparison);

    public static Void Sort<T, TComparer>(T[] array, TComparer comparer) where TComparer : Collections.IComparer<T>
        => Collections.Algorithms.Sort<T, TComparer>(new Span<T>(array), comparer);

    public static Void StableSort<T>(T[] array) where T : IComparable<T> => Collections.Algorithms.StableSort<T>(new Span<T>(array));

    public static Void StableSort<T>(T[] array, Comparison<T> comparison)
        => Collections.Algorithms.StableSort<T>(new Span<T>(array), comparison);

    // (Reverse and Contains of an array are those of Linq: Collections.Algorithms.Reverse(span), Collections.Algorithms.Contains.)

    public static Int32 IndexOf<T>(T[] array, T value) where T : IEquatable<T> => Collections.Algorithms.IndexOf<T>(new Span<T>(array), value);

    public static Int32 LastIndexOf<T>(T[] array, T value) where T : IEquatable<T>
        => Collections.Algorithms.LastIndexOf<T>(new Span<T>(array), value);

    // The index of the value in an array that is sorted; when there is none, the complement (~) of the index where it would be.
    public static Int32 BinarySearch<T>(T[] array, T value) where T : IComparable<T>
        => Collections.Algorithms.BinarySearch<T>(new Span<T>(array), value);

    // Sets all the items to the value.
    public static Void Fill<T>(T[] array, T value) => new Span<T>(array).Fill(value);

    // Sets all the items to the default value of the type.
    public static Void Clear<T>(T[] array) => new Span<T>(array).Clear();

    // Copies the count of items of the source to the destination (the arrays can be the same one).
    public static Void Copy<T>(T[] source, T[] destination, Int32 count)
        => new Span<T>(source, 0, count).CopyTo(new Span<T>(destination));

    // A new array of the length with the items of the array that fit it.
    public static T[] Resized<T>(T[] array, Int32 length)
    {
        if (length < 0)
            throw new OutOfRangeException();

        T[] result = new T[length];
        Int32 n = array == null? 0 : (array.Length < length? array.Length : length);

        for (Int32 k = 0; k < n; k++)
            result[k] = array[k];

        return result;
    }
}

////////// ////////// ////////// ////////// //////////

// The base type of the arrays of T: T[], T[,] and the others are derived from it, an array is
// one-dimensional for it: the items are in the order of the rows (the last index changes first).
// An array is a collection that is read by the interface: it has the count, the indexer by one
// index, and the enumerator of the items. (The foreach of an array is made by the compiler.)
[Internal]
public abstract class Array<T> : Array, Collections.IReadOnlyList<T>
{
    // Gets/Sets value of specified index.
    public T this[Int32 index]
    {
        get
        {
            return Internal.Array_GetValue<T>(index, this);
        }
        set
        {
            Internal.Array_SetValue<T>(value, index, this);
        }
    }

    // The number of the items.
    Int32 Collections.IReadOnlyCollection<T>.Count
    {
        get => this.Length;
    }

    // The enumerator of the items.
    Collections.IEnumerator<T> Collections.IEnumerable<T>.GetEnumerator()
    {
        return new Collections.ArrayEnumerator<T>(this);
    }
}

////////// ////////// ////////// ////////// //////////

// The element of an array as a reference: the call of a language that writes the index of an array as a call (a(i) of vb) is made to it by the compiler.
// It can be read and assigned (a(i) = 5, a(i) += 1).
public static class ArrayHelper
{
    public static ref T Item<T>(T[] array, Int32 index) => ref array[index];

    public static ref T Item<T>(T[,] array, Int32 row, Int32 column) => ref array[row, column];

    // a(1..3) is the slice, a(^1) the item from the end (the language ranges in vb).
    public static T[] Item<T>(T[] array, Range range) => RangeHelper.Slice(array, range);

    public static ref T Item<T>(T[] array, Index index) => ref array[RangeHelper.Offset(index, array.Length)];
}
