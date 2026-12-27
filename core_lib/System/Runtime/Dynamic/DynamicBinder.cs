/*
 *  System.dll
 *
 *  The runtime binder of `dynamic` (the language dynamic): what a member, a call, an index, an operator or a conversion of a value of the type
 *  System.Dynamic is, by the type that the value has when the program runs.
 *  Here: the operator codes, the type names, the members and the caches.
 */

using Collections;
using Reflection;

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// The binder. The members are found by the reflection (the properties, the fields and the methods that the type of the object declares, and those of its base
// types), the operators of the numbers, the strings and the booleans are made here, those of the classes are the methods op_Add, op_Equal, ... that they have. The
// values are boxed, as the reflection takes them (Method.Invoke: the arguments of a number are the box of exactly the type of the parameter, so the numbers are
// converted before the call).
public static partial class DynamicBinder
{
    // The operators.
    public const Int32 Add = 1;
    public const Int32 Sub = 2;
    public const Int32 Mul = 3;
    public const Int32 Div = 4;
    public const Int32 Mod = 5;
    public const Int32 BitAnd = 6;
    public const Int32 BitOr = 7;
    public const Int32 BitXor = 8;
    public const Int32 LeftShift = 9;
    public const Int32 RightShift = 10;
    public const Int32 Greater = 11;
    public const Int32 GreaterEqual = 12;
    public const Int32 Less = 13;
    public const Int32 LessEqual = 14;
    public const Int32 Equal = 15;
    public const Int32 NotEqual = 16;

    public const Int32 Minus = 21;
    public const Int32 Positive = 22;
    public const Int32 BitNot = 23;
    public const Int32 LogicNot = 24;

    ////////// ////////// ////////// ////////// //////////
    // The type names.

    private static String __TypeName(Object? value) => value == null? "null" : Type.GetType(value).NameInAssembly;

    private static RuntimeBinderException __NoMember(Object? target, String name)
        => new RuntimeBinderException("'" + __TypeName(target) + "' does not contain a definition for '" + name + "'");

    private static void __CheckTarget(Object? target)
    {
        if (target == null)
            throw new RuntimeBinderException("Cannot perform runtime binding on a null reference");
    }

    ////////// ////////// ////////// ////////// //////////
    // Members.

    public static Object? GetMember(Object? target, String name)
    {
        __CheckTarget(target);

        if (target is IDynamicMembers members)
        {
            Object? result;
            if (members.TryGetMember(name, out result))
                return result;
        }

        Object? found = __FindMember(Type.GetType(target), name, false);
        if (found is Property property)
            return property.GetValue(target);

        if (found is Field field)
            return field.GetValue(target);

        throw __NoMember(target, name);
    }

    public static void SetMember(Object? target, String name, Object? value)
    {
        __CheckTarget(target);

        if (target is IDynamicMembers members)
        {
            if (members.TrySetMember(name, value))
                return;
        }

        Object? found = __FindMember(Type.GetType(target), name, true);
        if (found is Property property)
        {
            property.SetValue(target, __CoerceTo(value, property.MemberType));
            return;
        }

        if (found is Field field)
        {
            field.SetValue(target, __CoerceTo(value, field.MemberType));
            return;
        }

        throw __NoMember(target, name);
    }

    ////////// ////////// ////////// ////////// //////////
    // The caches of the sites: what the reflection finds for a type and a name does not change, so it is found once (the arguments are scored at each call, they are
    // values).

    private static Object __cacheLock = new Object();
    private static Dictionary<String, Object?> __memberCache = new Dictionary<String, Object?>();
    private static Dictionary<String, List<Method>> __methodCache = new Dictionary<String, List<Method>>();

    // The property or the field of the name that the type or a base type declares (the first one that can be read, or written): null when there is none.
    private static Object? __FindMember(Type type, String name, Boolean write)
    {
        String key = (write? "w:" : "r:") + type.NameInAssembly + "|" + name;

        lock (__cacheLock)
        {
            Object? cached;
            if (__memberCache.TryGetValue(key, out cached))
                return cached;
        }

        Object? found = null;
        for (Type? t = type; t != null && found == null; t = t.BaseType)
        {
            Property? property = t.GetProperty(name);
            if (property != null && (write? property.SetMethod != null : property.CanRead))
            {
                found = property;
                break;
            }

            Field? field = t.GetField(name);
            if (field != null)
                found = field;
        }

        lock (__cacheLock)
        {
            __memberCache[key] = found;
        }

        return found;
    }

    // The value as a member of the type takes it: a number is converted to the type of the member.
    private static Object? __CoerceTo(Object? value, Type? type)
    {
        if (value == null || type == null || __NumberClass(value) == 0)
            return value;

        String name = type.NameInAssembly;
        return __IsNumberName(name)? __BoxNumber(value, name) : value;
    }
}
