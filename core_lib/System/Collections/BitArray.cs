/*
 *  System.dll
 *
 *  BitArray: an array of bits, 32 of them in an Int32.
 */

namespace Collections;

////////// ////////// ////////// ////////// //////////

// A fixed number of bits, each of them is a Boolean. The operations of two arrays (And, Or, Xor) need the same length.
public class BitArray : IReadOnlyCollection<Boolean>, IEnumerable
{
    // The array of the length, all the bits are the value.
    public BitArray(Int32 length, Boolean value)
    {
        if (length < 0)
            throw new OutOfRangeException();

        __length = length;
        __words = new Int32[(length + 31) / 32];

        if (value)
            SetAll(true);
    }

    public BitArray(Int32 length) : this(length, false)
    {
    }

    // A copy of an array.
    public BitArray(BitArray other)
    {
        __length = other.__length;
        __words = new Int32[other.__words.Length];

        for (Int32 i = 0; i < __words.Length; i++)
            __words[i] = other.__words[i];
    }

    // The number of bits.
    public Int32 Length => __length;

    public Int32 Count => __length;

    public Boolean this[Int32 index]
    {
        get => Get(index);
        set { Set(index, value); }
    }

    public Boolean Get(Int32 index)
    {
        if (index < 0 || index >= __length)
            throw new OutOfRangeException();

        return (__words[index >> 5] & (1 << (index & 31))) != 0;
    }

    public Void Set(Int32 index, Boolean value)
    {
        if (index < 0 || index >= __length)
            throw new OutOfRangeException();

        if (value)
            __words[index >> 5] = __words[index >> 5] | (1 << (index & 31));
        else
            __words[index >> 5] = __words[index >> 5] & ~(1 << (index & 31));
    }

    public Void SetAll(Boolean value)
    {
        for (Int32 i = 0; i < __words.Length; i++)
            __words[i] = value? -1 : 0;

        __ClearTail();
    }

    // Each bit is the opposite one.
    public BitArray Not()
    {
        for (Int32 i = 0; i < __words.Length; i++)
            __words[i] = ~__words[i];

        __ClearTail();
        return this;
    }

    // Each bit is the result of the operation with the bit of the other array (the arrays are changed, and returned).
    public BitArray And(BitArray other)
    {
        __CheckLength(other);

        for (Int32 i = 0; i < __words.Length; i++)
            __words[i] = __words[i] & other.__words[i];

        return this;
    }

    public BitArray Or(BitArray other)
    {
        __CheckLength(other);

        for (Int32 i = 0; i < __words.Length; i++)
            __words[i] = __words[i] | other.__words[i];

        return this;
    }

    public BitArray Xor(BitArray other)
    {
        __CheckLength(other);

        for (Int32 i = 0; i < __words.Length; i++)
            __words[i] = __words[i] ^ other.__words[i];

        return this;
    }

    // The number of the bits that are set.
    public Int32 CountOnes()
    {
        Int32 count = 0;

        for (Int32 i = 0; i < __words.Length; i++)
        {
            UInt32 bits = (UInt32)__words[i];
            while (bits != 0)
            {
                bits = bits & (bits - 1);
                count++;
            }
        }

        return count;
    }

    // Whether a bit is set (all the bits are set).
    public Boolean Any() => CountOnes() > 0;

    public Boolean All() => CountOnes() == __length;

    // The index of the first bit that is the value from the start, -1 if there is none.
    public Int32 IndexOf(Boolean value, Int32 start)
    {
        for (Int32 i = start; i < __length; i++)
        {
            if (Get(i) == value)
                return i;
        }

        return -1;
    }

    public Boolean[] ToArray()
    {
        Boolean[] array = new Boolean[__length];
        for (Int32 i = 0; i < __length; i++)
            array[i] = Get(i);

        return array;
    }

    IEnumerator IEnumerable.GetEnumerator() => new ObjectEnumerator<Boolean>(((IEnumerable<Boolean>)this).GetEnumerator());

    public IEnumerator<Boolean> GetEnumerator() => new ArrayEnumerator<Boolean>(ToArray());

    private Void __CheckLength(BitArray other)
    {
        if (other.__length != __length)
            throw new ArgumentException();
    }

    // The bits after the length of the last word are zero.
    private Void __ClearTail()
    {
        Int32 rest = __length & 31;
        if (rest != 0)
            __words[__words.Length - 1] = __words[__words.Length - 1] & ((1 << rest) - 1);
    }

    private Int32[] __words;
    private Int32 __length;
}
