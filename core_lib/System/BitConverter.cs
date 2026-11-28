/*
 *  System.dll
 *
 *  BitConverter: the numbers as bytes (little endian), and the bits of the floating point numbers.
 */

////////// ////////// ////////// ////////// //////////

public static class BitConverter
{
    // The bytes of the numbers are the ones of this machine: the least significant first.
    public static Boolean IsLittleEndian => true;

    ////////// ////////// ////////// ////////// //////////
    // The bits of the floating point numbers

    public static Int64 DoubleToInt64Bits(Double value) => Internal.Math_DoubleToBits(value);

    public static Double Int64BitsToDouble(Int64 bits) => Internal.Math_DoubleFromBits(bits);

    public static Int32 SingleToInt32Bits(Single value) => Internal.Math_SingleToBits((Double)value);

    public static Single Int32BitsToSingle(Int32 bits) => (Single)Internal.Math_SingleFromBits(bits);

    public static UInt64 DoubleToUInt64Bits(Double value) => (UInt64)Internal.Math_DoubleToBits(value);

    public static Double UInt64BitsToDouble(UInt64 bits) => Internal.Math_DoubleFromBits((Int64)bits);

    public static UInt32 SingleToUInt32Bits(Single value) => (UInt32)Internal.Math_SingleToBits((Double)value);

    public static Single UInt32BitsToSingle(UInt32 bits) => (Single)Internal.Math_SingleFromBits((Int32)bits);

    ////////// ////////// ////////// ////////// //////////
    // The bytes of the numbers

    public static UInt8[] GetBytes(Boolean value) => new UInt8[] { value? (UInt8)1 : (UInt8)0 };

    public static UInt8[] GetBytes(Char value) => __Bytes((UInt64)value, 2);

    public static UInt8[] GetBytes(Int8 value) => new UInt8[] { (UInt8)value };

    public static UInt8[] GetBytes(UInt8 value) => new UInt8[] { value };

    public static UInt8[] GetBytes(Int16 value) => __Bytes((UInt64)(Int64)value, 2);

    public static UInt8[] GetBytes(UInt16 value) => __Bytes((UInt64)value, 2);

    public static UInt8[] GetBytes(Int32 value) => __Bytes((UInt64)(Int64)value, 4);

    public static UInt8[] GetBytes(UInt32 value) => __Bytes((UInt64)value, 4);

    public static UInt8[] GetBytes(Int64 value) => __Bytes((UInt64)value, 8);

    public static UInt8[] GetBytes(UInt64 value) => __Bytes(value, 8);

    public static UInt8[] GetBytes(Single value) => __Bytes((UInt64)(UInt32)SingleToInt32Bits(value), 4);

    public static UInt8[] GetBytes(Double value) => __Bytes((UInt64)DoubleToInt64Bits(value), 8);

    public static Boolean ToBoolean(UInt8[] value, Int32 startIndex) => __Number(value, startIndex, 1) != 0;

    public static Char ToChar(UInt8[] value, Int32 startIndex) => (Char)__Number(value, startIndex, 2);

    public static Int8 ToInt8(UInt8[] value, Int32 startIndex) => (Int8)(Int64)__Number(value, startIndex, 1);

    public static UInt8 ToUInt8(UInt8[] value, Int32 startIndex) => (UInt8)__Number(value, startIndex, 1);

    public static Int16 ToInt16(UInt8[] value, Int32 startIndex) => (Int16)(Int64)__Number(value, startIndex, 2);

    public static UInt16 ToUInt16(UInt8[] value, Int32 startIndex) => (UInt16)__Number(value, startIndex, 2);

    public static Int32 ToInt32(UInt8[] value, Int32 startIndex) => (Int32)(Int64)__Number(value, startIndex, 4);

    public static UInt32 ToUInt32(UInt8[] value, Int32 startIndex) => (UInt32)__Number(value, startIndex, 4);

    public static Int64 ToInt64(UInt8[] value, Int32 startIndex) => (Int64)__Number(value, startIndex, 8);

    public static UInt64 ToUInt64(UInt8[] value, Int32 startIndex) => __Number(value, startIndex, 8);

    public static Single ToSingle(UInt8[] value, Int32 startIndex) => Int32BitsToSingle((Int32)(Int64)__Number(value, startIndex, 4));

    public static Double ToDouble(UInt8[] value, Int32 startIndex) => Int64BitsToDouble((Int64)__Number(value, startIndex, 8));

    ////////// ////////// ////////// ////////// //////////
    // Text

    // The bytes as two hexadecimal digits each, with a "-" between them: "0A-FF-10".
    public static String ToString(UInt8[] value) => ToString(value, 0, value.Length);

    public static String ToString(UInt8[] value, Int32 startIndex, Int32 length)
    {
        if (startIndex < 0 || length < 0 || startIndex > value.Length - length)
            throw new OutOfRangeException();

        String digits = "0123456789ABCDEF";
        String result = "";

        for (Int32 k = 0; k < length; k++)
        {
            Int32 b = (Int32)value[startIndex + k];
            result += (k == 0? "" : "-") + digits[b >> 4] + digits[b & 15];
        }

        return result;
    }

    private static UInt8[] __Bytes(UInt64 bits, Int32 count)
    {
        UInt8[] bytes = new UInt8[count];

        for (Int32 k = 0; k < count; k++)
            bytes[k] = (UInt8)((bits >> (8 * k)) & 255);

        return bytes;
    }

    private static UInt64 __Number(UInt8[] value, Int32 startIndex, Int32 count)
    {
        if (value == null)
            throw new ArgumentException();

        if (startIndex < 0 || startIndex > value.Length - count)
            throw new OutOfRangeException();

        UInt64 bits = 0;
        for (Int32 k = 0; k < count; k++)
            bits = bits | ((UInt64)value[startIndex + k] << (8 * k));

        return bits;
    }
}
