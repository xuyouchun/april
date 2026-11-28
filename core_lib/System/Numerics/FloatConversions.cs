/*
 *  System.dll
 *
 *  FloatConversions: what the floating point types need to convert a number of another type to themselves, and
 *  themselves to a number of another type (CreateChecked, CreateSaturating, CreateTruncating, TryConvertFrom*,
 *  TryConvertTo*). A number is read as a Double (it holds the value of Single and of the integers of up to 53 bits;
 *  the bigger integers are rounded as the language rounds them).
 */

namespace Numerics;

////////// ////////// ////////// ////////// //////////

public static class FloatConversions
{
    public const Int32 Checked = 0;

    public const Int32 Saturating = 1;

    public const Int32 Truncating = 2;

    // Reads the value of a number of the types of the library: Single, Double and the 8 integer types. False if TOther is
    // not one of them.
    public static Boolean TryRead<TOther>(TOther value, out Double result)
    {
        Object boxed = value;

        if (boxed is Double)
        {
            result = (Double)boxed;
            return true;
        }

        if (boxed is Single)
        {
            result = (Double)(Single)boxed;
            return true;
        }

        Boolean negative;
        UInt64 magnitude;

        if (IntegerConversions.TryRead(value, out negative, out magnitude))
        {
            result = negative? -(Double)magnitude : (Double)magnitude;
            return true;
        }

        result = 0;
        return false;
    }

    // Writes the value as a number of the type TTarget, that is one of the types of the library (see TryRead). The mode is
    // Checked (a value that does not fit, or NaN, is an OverflowException), Saturating (the lowest or the highest value of
    // the type; NaN is 0) or Truncating (as Saturating).
    public static Boolean TryWrite<TTarget>(Double value, Int32 mode, out TTarget result)
    {
        Object probe = default(TTarget);
        Object boxed;

        if (probe is Double)
        {
            boxed = value;
        }
        else if (probe is Single)
        {
            boxed = (Single)value;
        }
        else if (probe is Int32)
        {
            boxed = (Int32)(Int64)__Integer(value, mode, 32, true);
        }
        else if (probe is UInt32)
        {
            boxed = (UInt32)__Integer(value, mode, 32, false);
        }
        else if (probe is Int64)
        {
            boxed = (Int64)__Integer(value, mode, 64, true);
        }
        else if (probe is UInt64)
        {
            boxed = (UInt64)__Integer(value, mode, 64, false);
        }
        else if (probe is Int8)
        {
            boxed = (Int8)(Int64)__Integer(value, mode, 8, true);
        }
        else if (probe is UInt8)
        {
            boxed = (UInt8)__Integer(value, mode, 8, false);
        }
        else if (probe is Int16)
        {
            boxed = (Int16)(Int64)__Integer(value, mode, 16, true);
        }
        else if (probe is UInt16)
        {
            boxed = (UInt16)__Integer(value, mode, 16, false);
        }
        else
        {
            result = default(TTarget);
            return false;
        }

        result = (TTarget)boxed;
        return true;
    }

    // The bits of the integer (the low bits of its two's complement, as a UInt64) of the value that is cut to its integer
    // part: an integer of the bits that is signed or not.
    private static UInt64 __Integer(Double value, Int32 mode, Int32 bits, Boolean signed)
    {
        if (value != value)
        {
            if (mode == Checked)
                throw new OverflowException();

            return (UInt64)0;
        }

        Double whole = Internal.Math_Truncate(value);

        // The range: [min, limit) where the limit is a power of 2 (the doubles do not have the highest value of an Int64).
        Double limit = Internal.Math_Exp2(signed? bits - 1 : bits);
        Double min = signed? -limit : 0;

        if (whole < min || whole >= limit)
        {
            if (mode == Checked)
                throw new OverflowException();

            if (whole < min)
                return signed? __Bits(true, (UInt64)1 << (bits - 1)) : (UInt64)0;

            if (signed)
                return ((UInt64)1 << (bits - 1)) - 1;

            return bits == 64? (UInt64)18446744073709551615 : ((UInt64)1 << bits) - 1;
        }

        if (signed)
            return (UInt64)(Int64)whole;

        return (UInt64)whole;
    }

    private static UInt64 __Bits(Boolean negative, UInt64 magnitude) => negative? ~magnitude + (UInt64)1 : magnitude;
}
