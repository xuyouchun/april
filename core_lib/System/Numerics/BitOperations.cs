/*
 *  System.dll
 *
 *  BitOperations: the bits of the integers of 32 and 64 bits (the count, the position of the first and the last bit, the rotation).
 */

namespace Numerics;

////////// ////////// ////////// ////////// //////////

public static class BitOperations
{
    // The number of the bits that are 1.
    public static Int32 PopCount(UInt32 value)
    {
        Int32 count = 0;
        while (value != 0)
        {
            value = value & (value - 1);
            count++;
        }

        return count;
    }

    public static Int32 PopCount(UInt64 value)
    {
        Int32 count = 0;
        while (value != 0)
        {
            value = value & (value - 1);
            count++;
        }

        return count;
    }

    // The number of the bits that are 0 before the first bit that is 1 (32, 64 for 0).
    public static Int32 LeadingZeroCount(UInt32 value)
    {
        if (value == 0)
            return 32;

        Int32 count = 0;
        while ((value & 2147483648) == 0)
        {
            value = value << 1;
            count++;
        }

        return count;
    }

    public static Int32 LeadingZeroCount(UInt64 value)
    {
        if (value == 0)
            return 64;

        Int32 count = 0;
        while ((value & 9223372036854775808) == 0)
        {
            value = value << 1;
            count++;
        }

        return count;
    }

    // The number of the bits that are 0 after the last bit that is 1.
    public static Int32 TrailingZeroCount(UInt32 value)
    {
        if (value == 0)
            return 32;

        Int32 count = 0;
        while ((value & 1) == 0)
        {
            value = value >> 1;
            count++;
        }

        return count;
    }

    public static Int32 TrailingZeroCount(UInt64 value)
    {
        if (value == 0)
            return 64;

        Int32 count = 0;
        while ((value & 1) == 0)
        {
            value = value >> 1;
            count++;
        }

        return count;
    }

    // The base 2 logarithm, rounded down (0 for 0).
    public static Int32 Log2(UInt32 value) => value == 0? 0 : 31 - LeadingZeroCount(value);

    public static Int32 Log2(UInt64 value) => value == 0? 0 : 63 - LeadingZeroCount(value);

    public static Boolean IsPow2(UInt32 value) => value != 0 && (value & (value - 1)) == 0;

    public static Boolean IsPow2(UInt64 value) => value != 0 && (value & (value - 1)) == 0;

    public static Boolean IsPow2(Int32 value) => value > 0 && (value & (value - 1)) == 0;

    public static Boolean IsPow2(Int64 value) => value > 0 && (value & (value - 1)) == 0;

    // The smallest power of 2 that is not smaller than the value (0 when it does not fit).
    public static UInt32 RoundUpToPowerOf2(UInt32 value)
    {
        if (value <= 1)
            return (UInt32)1;

        if (value > 2147483648)
            return (UInt32)0;

        return (UInt32)((UInt32)1 << (32 - LeadingZeroCount((UInt32)(value - 1))));
    }

    public static UInt64 RoundUpToPowerOf2(UInt64 value)
    {
        if (value <= 1)
            return (UInt64)1;

        if (value > 9223372036854775808)
            return (UInt64)0;

        return (UInt64)((UInt64)1 << (64 - LeadingZeroCount((UInt64)(value - 1))));
    }

    public static UInt32 RotateLeft(UInt32 value, Int32 offset)
    {
        Int32 n = offset & 31;
        return n == 0? value : (UInt32)((value << n) | (value >> (32 - n)));
    }

    public static UInt32 RotateRight(UInt32 value, Int32 offset)
    {
        Int32 n = offset & 31;
        return n == 0? value : (UInt32)((value >> n) | (value << (32 - n)));
    }

    public static UInt64 RotateLeft(UInt64 value, Int32 offset)
    {
        Int32 n = offset & 63;
        return n == 0? value : (UInt64)((value << n) | (value >> (64 - n)));
    }

    public static UInt64 RotateRight(UInt64 value, Int32 offset)
    {
        Int32 n = offset & 63;
        return n == 0? value : (UInt64)((value >> n) | (value << (64 - n)));
    }
}
