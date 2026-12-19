/*
 *  System.dll
 *
 *  The functions of vb that tell what a value is (IsNothing, IsNumeric, TypeName ...).
 */

namespace Compiler.Languages.VisualBasic;

public static class Information
{
    public static Boolean IsNothing(Object? value) => value == null;

    public static Boolean IsNumeric(Object? value)
    {
        if (value == null)
            return false;

        String? text = value as String;
        if (text != null)
        {
            Double number;
            return Double.TryParse(text.Trim(), out number);
        }

        return value is Int32 || value is Int64 || value is Int16 || value is UInt8 || value is Int8 || value is UInt16 || value is UInt32
            || value is UInt64 || value is Single || value is Double || value is Decimal;
    }

    // The names that vb gives to its types: Integer, Long, ...
    public static String TypeName(Object? value)
    {
        if (value == null)
            return "Nothing";

        if (value is Int32) return "Integer";
        if (value is Int64) return "Long";
        if (value is Int16) return "Short";
        if (value is UInt8) return "Byte";
        if (value is Int8) return "SByte";
        if (value is UInt32) return "UInteger";
        if (value is UInt64) return "ULong";
        if (value is UInt16) return "UShort";
        return Reflection.Type.GetType(value).Name;
    }
}
