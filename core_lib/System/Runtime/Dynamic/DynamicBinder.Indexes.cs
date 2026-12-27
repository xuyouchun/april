/*
 *  System.dll
 *
 *  DynamicBinder: the indexes and the conversions.
 */

using Collections;
using Reflection;

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// The binder (see DynamicBinder.cs).
public static partial class DynamicBinder
{
    ////////// ////////// ////////// ////////// //////////
    // Indexes.

    public static Object? GetIndex(Object? target, Array<Object?> indexes)
    {
        __CheckTarget(target);

        if (target is Array array && indexes.Length == 1 && __NumberClass(indexes[0]) != 0)
            return array.GetValue((Int32)__ToInt64(indexes[0]));

        return Invoke(target, "get_Item", indexes);
    }

    public static void SetIndex(Object? target, Array<Object?> indexes, Object? value)
    {
        __CheckTarget(target);

        if (target is Array array && indexes.Length == 1 && __NumberClass(indexes[0]) != 0)
        {
            array.SetValue(__CoerceTo(value, Type.GetType(target).GetElementType()), (Int32)__ToInt64(indexes[0]));
            return;
        }

        Object?[] args = new Object?[indexes.Length + 1];
        for (Int32 k = 0; k < indexes.Length; k++)
            args[k] = indexes[k];

        args[indexes.Length] = value;
        Invoke(target, "set_Item", args);
    }

    ////////// ////////// ////////// ////////// //////////
    // Conversions.

    public static T Convert<T>(Object? value)
    {
        Type type = typeof(T);

        if (value == null)
        {
            if (type.IsStruct || type.IsEnum)
                throw new RuntimeBinderException("Cannot convert null to '" + type.NameInAssembly + "'");

            return default(T);
        }

        if (value is T same)
            return same;

        String name = type.NameInAssembly;
        if (__NumberClass(value) != 0 && __IsNumberName(name))
            return (T)__BoxNumber(value, name);

        throw new RuntimeBinderException("Cannot convert type '" + __TypeName(value) + "' to '" + name + "'");
    }
}
