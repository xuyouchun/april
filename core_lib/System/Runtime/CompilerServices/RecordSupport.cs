/*
 *  System.dll
 *
 *  The helpers of the code that the language records makes (record Point(Int32 X, Int32 Y);).
 */

using Collections;

namespace Runtime.CompilerServices;

////////// ////////// ////////// ////////// //////////

// What the Equals, GetHashCode and ToString of a record use: the equality and the hash code of a value by its type (the primitive types,
// IEquatable<T>, or the Equals of the object), and the text of a value (null is empty).
public static class RecordSupport
{
    // Whether the object is null (the operators == of a record are not used).
    public static Boolean IsNull(Object? value) => Utilities.ObjectUtility.ReferenceEquals(value, null);

    // Whether the two are the same object.
    public static Boolean IsSame(Object? a, Object? b) => Utilities.ObjectUtility.ReferenceEquals(a, b);

    // Whether the two objects are of the same type (a record is not equal to an object of the type that derives from it).
    public static Boolean SameType(Object a, Object b) => Utilities.ObjectUtility.GetType(a).Equals(Utilities.ObjectUtility.GetType(b));

    // Whether two values are equal.
    public static Boolean Same<T>(T a, T b) => EqualityComparer<T>.Default.Equals(a, b);

    // The hash code of a value (0 for null).
    public static Int32 Hash<T>(T value)
    {
        Object? o = (Object?)value;
        return o == null? 0 : EqualityComparer<T>.Default.GetHashCode(value);
    }

    // The hash code of the values: the first one and the next one.
    public static Int32 Mix(Int32 hash, Int32 value) => HashCode.Combine(hash, value);

    // The text of a value (null is empty).
    public static String Text<T>(T value)
    {
        Object? o = (Object?)value;
        return o == null? "" : Utilities.ObjectUtility.ToString(o);
    }
}
