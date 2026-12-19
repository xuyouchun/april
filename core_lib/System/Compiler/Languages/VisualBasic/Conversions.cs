/*
 *  System.dll
 *
 *  The conversion functions of vb (CInt, CDbl, CStr, CBool ...). A number that is not an integer is rounded to the nearest integer (to the even one when it is
 *  in the middle), as vb does; a text is read as a number.
 */

namespace Compiler.Languages.VisualBasic;

public static class Conversions
{
    // #1/2/2020# (the month first), #1/2/2020 3:04:05 PM#.
    public static DateTime ParseDate(String text) => DateTime.Parse(text.Trim());

    private static Double __ToDouble(String? text) => text == null? 0 : Double.Parse(text.Trim());

    private static Double __ToDouble(Object? value)
    {
        if (value == null) return 0;
        if (value is Enum) return (Double)Internal.Enum_GetNumber(value);
        if (value is Double) return (Double)value;
        if (value is Int32) return (Double)(Int32)value;
        if (value is Int64) return (Double)(Int64)value;
        if (value is Single) return (Double)(Single)value;
        if (value is Decimal) return (Double)(Decimal)value;
        if (value is Boolean) return (Boolean)value? -1 : 0;
        if (value is String) return __ToDouble((String)value);
        if (value is Int16) return (Double)(Int16)value;
        if (value is UInt8) return (Double)(UInt8)value;
        if (value is UInt32) return (Double)(UInt32)value;
        if (value is UInt64) return (Double)(UInt64)value;
        if (value is UInt16) return (Double)(UInt16)value;
        if (value is Int8) return (Double)(Int8)value;
        throw new InvalidCastException("the value cannot be converted to a number");
    }

    public static Int32 CInt(Int32 value) => value;
    public static Int32 CInt(Double value) => (Int32)Math.Round(value);
    public static Int32 CInt(Single value) => (Int32)Math.Round((Double)value);
    public static Int32 CInt(Decimal value) => (Int32)Math.Round((Double)value);
    public static Int32 CInt(Boolean value) => value? (Int32)(-1) : (Int32)0;
    public static Int32 CInt(String? value) => (Int32)Math.Round(__ToDouble(value));
    public static Int32 CInt(Object? value) => (Int32)Math.Round(__ToDouble(value));
    public static Int64 CLng(Int64 value) => value;
    public static Int64 CLng(Double value) => (Int64)Math.Round(value);
    public static Int64 CLng(Single value) => (Int64)Math.Round((Double)value);
    public static Int64 CLng(Decimal value) => (Int64)Math.Round((Double)value);
    public static Int64 CLng(Boolean value) => value? (Int64)(-1) : (Int64)0;
    public static Int64 CLng(String? value) => (Int64)Math.Round(__ToDouble(value));
    public static Int64 CLng(Object? value) => (Int64)Math.Round(__ToDouble(value));
    public static Int16 CShort(Int16 value) => value;
    public static Int16 CShort(Double value) => (Int16)Math.Round(value);
    public static Int16 CShort(Single value) => (Int16)Math.Round((Double)value);
    public static Int16 CShort(Decimal value) => (Int16)Math.Round((Double)value);
    public static Int16 CShort(Boolean value) => value? (Int16)(-1) : (Int16)0;
    public static Int16 CShort(String? value) => (Int16)Math.Round(__ToDouble(value));
    public static Int16 CShort(Object? value) => (Int16)Math.Round(__ToDouble(value));
    public static UInt8 CByte(UInt8 value) => value;
    public static UInt8 CByte(Double value) => (UInt8)Math.Round(value);
    public static UInt8 CByte(Single value) => (UInt8)Math.Round((Double)value);
    public static UInt8 CByte(Decimal value) => (UInt8)Math.Round((Double)value);
    public static UInt8 CByte(Boolean value) => value? (UInt8)(-1) : (UInt8)0;
    public static UInt8 CByte(String? value) => (UInt8)Math.Round(__ToDouble(value));
    public static UInt8 CByte(Object? value) => (UInt8)Math.Round(__ToDouble(value));
    public static Int8 CSByte(Int8 value) => value;
    public static Int8 CSByte(Double value) => (Int8)Math.Round(value);
    public static Int8 CSByte(Single value) => (Int8)Math.Round((Double)value);
    public static Int8 CSByte(Decimal value) => (Int8)Math.Round((Double)value);
    public static Int8 CSByte(Boolean value) => value? (Int8)(-1) : (Int8)0;
    public static Int8 CSByte(String? value) => (Int8)Math.Round(__ToDouble(value));
    public static Int8 CSByte(Object? value) => (Int8)Math.Round(__ToDouble(value));
    public static UInt32 CUInt(UInt32 value) => value;
    public static UInt32 CUInt(Double value) => (UInt32)Math.Round(value);
    public static UInt32 CUInt(Single value) => (UInt32)Math.Round((Double)value);
    public static UInt32 CUInt(Decimal value) => (UInt32)Math.Round((Double)value);
    public static UInt32 CUInt(Boolean value) => value? (UInt32)(-1) : (UInt32)0;
    public static UInt32 CUInt(String? value) => (UInt32)Math.Round(__ToDouble(value));
    public static UInt32 CUInt(Object? value) => (UInt32)Math.Round(__ToDouble(value));
    public static UInt64 CULng(UInt64 value) => value;
    public static UInt64 CULng(Double value) => (UInt64)Math.Round(value);
    public static UInt64 CULng(Single value) => (UInt64)Math.Round((Double)value);
    public static UInt64 CULng(Decimal value) => (UInt64)Math.Round((Double)value);
    public static UInt64 CULng(Boolean value) => value? (UInt64)(-1) : (UInt64)0;
    public static UInt64 CULng(String? value) => (UInt64)Math.Round(__ToDouble(value));
    public static UInt64 CULng(Object? value) => (UInt64)Math.Round(__ToDouble(value));
    public static UInt16 CUShort(UInt16 value) => value;
    public static UInt16 CUShort(Double value) => (UInt16)Math.Round(value);
    public static UInt16 CUShort(Single value) => (UInt16)Math.Round((Double)value);
    public static UInt16 CUShort(Decimal value) => (UInt16)Math.Round((Double)value);
    public static UInt16 CUShort(Boolean value) => value? (UInt16)(-1) : (UInt16)0;
    public static UInt16 CUShort(String? value) => (UInt16)Math.Round(__ToDouble(value));
    public static UInt16 CUShort(Object? value) => (UInt16)Math.Round(__ToDouble(value));    public static Int32 CInt(Int64 value) => (Int32)value;    public static Int64 CLng(Int32 value) => (Int64)value;    public static Int16 CShort(Int32 value) => (Int16)value;    public static Int16 CShort(Int64 value) => (Int16)value;    public static UInt8 CByte(Int32 value) => (UInt8)value;    public static UInt8 CByte(Int64 value) => (UInt8)value;    public static Int8 CSByte(Int32 value) => (Int8)value;    public static Int8 CSByte(Int64 value) => (Int8)value;    public static UInt32 CUInt(Int32 value) => (UInt32)value;    public static UInt32 CUInt(Int64 value) => (UInt32)value;    public static UInt64 CULng(Int32 value) => (UInt64)value;    public static UInt64 CULng(Int64 value) => (UInt64)value;    public static UInt16 CUShort(Int32 value) => (UInt16)value;    public static UInt16 CUShort(Int64 value) => (UInt16)value;
    public static Double CDbl(Double value) => value;
    public static Double CDbl(Int32 value) => (Double)value;
    public static Double CDbl(Int64 value) => (Double)value;
    public static Double CDbl(Single value) => (Double)value;
    public static Double CDbl(Decimal value) => (Double)value;
    public static Double CDbl(Boolean value) => value? -1 : 0;
    public static Double CDbl(String? value) => __ToDouble(value);
    public static Double CDbl(Object? value) => __ToDouble(value);

    public static Single CSng(Double value) => (Single)value;
    public static Single CSng(Int32 value) => (Single)value;
    public static Single CSng(String? value) => (Single)__ToDouble(value);
    public static Single CSng(Object? value) => (Single)__ToDouble(value);

    public static Decimal CDec(Double value) => (Decimal)value;
    public static Decimal CDec(Int32 value) => (Decimal)value;
    public static Decimal CDec(Int64 value) => (Decimal)value;
    public static Decimal CDec(String? value) => (Decimal)__ToDouble(value);
    public static Decimal CDec(Object? value) => (Decimal)__ToDouble(value);

    public static Boolean CBool(Boolean value) => value;
    public static Boolean CBool(Int32 value) => value != 0;
    public static Boolean CBool(Int64 value) => value != 0;
    public static Boolean CBool(Double value) => value != 0;
    public static Boolean CBool(String? value) => value != null && Boolean.Parse(value.Trim());
    public static Boolean CBool(Object? value)
    {
        if (value == null) return false;
        if (value is Boolean) return (Boolean)value;
        if (value is String) return CBool((String)value);
        return __ToDouble(value) != 0;
    }

    public static String CStr(String? value) => value == null? "" : value;
    public static String CStr(Int32 value) => value.ToString();
    public static String CStr(Int64 value) => value.ToString();
    public static String CStr(Double value) => value.ToString();
    public static String CStr(Boolean value) => value? "True" : "False";
    public static String CStr(Char value) => value.ToString();
    public static String CStr(Object? value) => value == null? "" : Utilities.ObjectUtility.ToString(value);

    public static Char CChar(Char value) => value;
    public static Char CChar(String? value) => value == null || value.Length == 0? '\0' : value[0];
    public static Char CChar(Int32 value) => (Char)value;

    public static Object? CObj(Object? value) => value;

    // ReDim a(4): a = RedimArray(a, 5, false); ReDim Preserve a(6): the items that fit are kept.
    public static T[] RedimArray<T>(T[]? source, Int32 length, Boolean preserve)
    {
        T[] result = new T[length];
        if (preserve && source != null)
        {
            Int32 count = source.Length < length? source.Length : length;
            for (Int32 k = 0; k < count; k++)
                result[k] = source[k];
        }

        return result;
    }
}
