/*
 *  System.dll
 *
 *  ObjectUtility: the functions of any object. The ones that have an object are extension methods (obj.HashOf(), obj.Format("N2"), a.Equals(b),
 *  obj.ToString(), obj.GetType()): an instance method of the type of the variable (IEquality.Equals, IStringable.ToString) is the one that is called when
 *  the type has it. They are in the namespace Utilities (using System.Utilities;), where the classes of functions are.
 */

using Reflection;

namespace Utilities;

////////// ////////// ////////// ////////// //////////

public static class ObjectUtility
{
    // Returns whether the two are the same object.
    public static Boolean ReferenceEquals(Object? obj1, Object? obj2)
        => Internal.Object_ReferenceEquals(obj1, obj2);

    // Returns whether the two objects are equal: IEquality of the first one, or the same object
    // when its type does not have it (two nulls are equal).
    public static Boolean Equals(this Object? obj1, Object? obj2)
    {
        if (obj1 == null)
            return obj2 == null;

        IEquality equality = obj1 as IEquality;
        return equality != null? equality.Equals(obj2) : Internal.Object_ReferenceEquals(obj1, obj2);
    }

    // Returns the hash code of the object: IEquality of it, or the identity of the object when
    // its type does not have it (the hash code of null is 0).
    public static Int32 HashOf(this Object? obj)
    {
        if (obj == null)
            return 0;

        IEquality equality = obj as IEquality;
        return equality != null? equality.GetHashCode() : Internal.Object_GetHashCode(obj);
    }

    // Returns the text of the object by a format: IFormattable of it (the numbers), or its text when it is not (the format is
    // ignored), and an empty string for null. What {obj:format} of String.Format and of the interpolated strings is.
    public static String Format(this Object? obj, String? format)
    {
        if (obj == null)
            return "";

        if (format != null && format.Length > 0)
        {
            IFormattable formattable = obj as IFormattable;
            if (formattable != null)
                return formattable.ToString(format);
        }

        return ToString(obj);
    }

    // The type of the object (the one that it was made with, not the one of the variable).
    public static Type GetType(this Object obj) => Type.GetType(obj);

    // Returns the text of the object: IStringable of it, or the text of its type when it does not have it (the text of null is an empty
    // string).
    public static String ToString(this Object? obj)
    {
        if (obj == null)
            return "";

        IStringable stringable = obj as IStringable;
        if (stringable != null)
            return stringable.ToString();

        return GetType(obj).ToString();
    }
}
