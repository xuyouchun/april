/*
 *  System.dll
 *
 *  Object and Enum. The functions that are of any object (ReferenceEquals, Equals, HashOf, Format, ToString, GetType) are in Utilities.ObjectUtility.
 */

using Reflection;

////////// ////////// ////////// ////////// //////////

[Internal]
public class Object
{
}

////////// ////////// ////////// ////////// //////////

// The base type of the types that are values: ValueType is the base of Struct, Enum and InlineArray.
[Internal]
public abstract class ValueType : Object
{
}

////////// ////////// ////////// ////////// //////////

// The base type of all the structs (the compiler gives it to each struct that does not derive from other).
[Internal]
public abstract class Struct : ValueType
{
}

////////// ////////// ////////// ////////// //////////

// The base type of the inline arrays (Int32[4], Int32 buf[4]): InlineArray<T, N> derives from it. Int32[4] and Int32[6] are different types.
public abstract class InlineArray : ValueType
{
}

////////// ////////// ////////// ////////// //////////

[Internal]
public abstract class Enum : ValueType, IStringable
{
    // The text of the value: the name of its item, the number when the value has no item (a number that is
    // cast to the enum).
    public String ToString()
    {
        String text = Internal.Enum_ToString(this);

        // A value that has no item of its own, of an enum that has [Flags]: the names of the items that it is made of.
        if (text.Length > 0 && (text[0] == '-' || (text[0] >= '0' && text[0] <= '9')))
        {
            String? flags = __FlagsText(Type.GetType(this), Internal.Enum_GetNumber(this));
            if (flags != null)
                return flags;
        }

        return text;
    }

    // Whether all the bits of the flag are in the value.
    public Boolean HasFlag(Enum flag)
    {
        Int64 bits = Internal.Enum_GetNumber(flag);
        return (Internal.Enum_GetNumber(this) & bits) == bits;
    }

    // The values of the items of an enum, in the order of their declaration (boxes of the enum).
    public static Object[] GetValues(Type enumType)
    {
        if (enumType == null || !enumType.IsEnum)
            throw new ArgumentException("the type is not an enum");

        Collections.List<Object> values = new Collections.List<Object>();
        foreach (Field field in enumType.GetFields())
        {
            if (field.IsConst)
                values.Add(field.GetValue(null));
        }

        return values.ToArray();
    }

    // The values of the items of the enum T.
    public static T[] GetValues<T>()
    {
        Object[] values = GetValues(typeof(T));
        T[] result = new T[values.Length];
        for (Int32 k = 0; k < values.Length; k++)
            result[k] = (T)values[k];

        return result;
    }

    // The names of the items of an enum, in the order of their declaration.
    public static String[] GetNames(Type enumType)
    {
        if (enumType == null || !enumType.IsEnum)
            throw new ArgumentException("the type is not an enum");

        Collections.List<String> names = new Collections.List<String>();
        foreach (Field field in enumType.GetFields())
        {
            if (field.IsConst)
                names.Add(field.Name);
        }

        return names.ToArray();
    }

    public static String[] GetNames<T>() => GetNames(typeof(T));

    private static String? __FlagsText(Type type, Int64 number)
    {
        Boolean flagged = false;
        foreach (Attribute attribute in type.GetAttributes())
        {
            if (attribute is FlagsAttribute)
                flagged = true;
        }

        if (!flagged || number == 0)
            return null;

        String result = "";
        Int64 rest = number;

        foreach (Field field in type.GetFields())
        {
            if (!field.IsConst)
                continue;

            Int64 item = Internal.Enum_GetNumber(field.GetValue(null));
            if (item == 0 || (rest & item) != item)
                continue;

            result = result.Length == 0? field.Name : result + ", " + field.Name;
            rest = rest & ~item;
        }

        // A bit that no item has: the number.
        return rest == 0? result : null;
    }

    // Parses the text: the name of an item, a number, or the ones that are separated by commas (the flags: they are
    // or-ed). The result is the box of a value of the enum.
    // Throws ArgumentException when the type is not an enum, or the text is not a value of it.
    public static Object Parse(Type enumType, String text, Boolean ignoreCase)
    {
        Object? result = __Parse(enumType, text, ignoreCase);
        if (result == null)
            throw new ArgumentException("the text is not a value of the enum " + enumType.NameInAssembly);

        return result;
    }

    public static Object Parse(Type enumType, String text) => Parse(enumType, text, false);

    // Parses the text, returns whether it is a value of the enum.
    public static Boolean TryParse(Type enumType, String text, Boolean ignoreCase, out Object? result)
    {
        result = __Parse(enumType, text, ignoreCase);
        return result != null;
    }

    public static Boolean TryParse(Type enumType, String text, out Object? result)
        => TryParse(enumType, text, false, out result);

    // Parses the text to the enum T.
    public static T Parse<T>(String text, Boolean ignoreCase) => (T)Parse(typeof(T), text, ignoreCase);

    public static T Parse<T>(String text) => (T)Parse(typeof(T), text, false);

    // Parses the text to the enum T, returns whether it is a value of it.
    public static Boolean TryParse<T>(String text, Boolean ignoreCase, out T result)
    {
        Object? value = __Parse(typeof(T), text, ignoreCase);
        if (value == null)
        {
            result = default(T);
            return false;
        }

        result = (T)value;
        return true;
    }

    public static Boolean TryParse<T>(String text, out T result) => TryParse<T>(text, false, out result);

    private static Object? __Parse(Type enumType, String text, Boolean ignoreCase)
    {
        if (enumType == null || !enumType.IsEnum || text == null)
            return null;

        return Internal.Enum_Parse(enumType, text, ignoreCase);
    }
}
