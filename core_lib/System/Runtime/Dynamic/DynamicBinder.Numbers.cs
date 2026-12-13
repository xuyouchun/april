/*
 *  System.dll
 *
 *  DynamicBinder: the numbers (the arithmetic classes and the conversions of the numbers).
 */

using Collections;
using Reflection;

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// The binder (see DynamicBinder.cs).
public static partial class DynamicBinder
{
    ////////// ////////// ////////// ////////// //////////
    // The numbers.

    // The class of a number, as the arithmetic of C# takes it: 1 Int32 (Int8, Int16, UInt8, UInt16, Char too), 2 UInt32, 3 Int64, 4 UInt64, 5 Single, 6 Double; 0
    // when the value is not a number.
    private static Int32 __NumberClass(Object? value)
    {
        if (value == null)
            return 0;

        if (value is Int32)
            return 1;

        if (value is Double)
            return 6;

        if (value is Int64)
            return 3;

        if (value is UInt32)
            return 2;

        if (value is UInt64)
            return 4;

        if (value is Single)
            return 5;

        if (value is Int8 || value is Int16 || value is UInt8 || value is UInt16 || value is Char)
            return 1;

        return 0;
    }

    private static Int64 __ToInt64(Object value)
    {
        if (value is Int32 a) return a;
        if (value is Int64 b) return b;
        if (value is UInt32 c) return c;
        if (value is UInt64 d) return (Int64)d;
        if (value is Int8 e) return e;
        if (value is Int16 f) return f;
        if (value is UInt8 g) return g;
        if (value is UInt16 h) return h;
        if (value is Char i) return (Int32)i;
        if (value is Double j) return (Int64)j;
        if (value is Single k) return (Int64)k;

        throw new RuntimeBinderException("'" + __TypeName(value) + "' is not a number");
    }

    private static UInt64 __ToUInt64(Object value)
    {
        if (value is UInt64 a) return a;

        return (UInt64)__ToInt64(value);
    }

    private static Double __ToDouble(Object value)
    {
        if (value is Double a) return a;
        if (value is Single b) return b;
        if (value is UInt64 c) return (Double)c;

        return (Double)__ToInt64(value);
    }

    // Whether the value of the number class `from` converts to the class `to` without loss (the operand of a binary operator).
    private static Boolean __IsSigned(Object value) => value is Int32 || value is Int64 || value is Int8 || value is Int16;

    // The names of the types that a number is converted to by an implicit conversion (the argument of a method), after the name of its own type.
    private static String __Widens(String source)
    {
        switch (source)
        {
            case "Int8":    return " Int8 Int16 Int32 Int64 Single Double ";
            case "UInt8":   return " UInt8 Int16 UInt16 Int32 UInt32 Int64 UInt64 Single Double ";
            case "Int16":   return " Int16 Int32 Int64 Single Double ";
            case "UInt16":  return " UInt16 Int32 UInt32 Int64 UInt64 Single Double ";
            case "Int32":   return " Int32 Int64 Single Double ";
            case "UInt32":  return " UInt32 Int64 UInt64 Single Double ";
            case "Int64":   return " Int64 Single Double ";
            case "UInt64":  return " UInt64 Single Double ";
            case "Char":    return " Char UInt16 Int32 UInt32 Int64 UInt64 Single Double ";
            case "Single":  return " Single Double ";
            case "Double":  return " Double ";
            default:        return "";
        }
    }

    private static Boolean __IsNumberName(String name) => __Widens(name).Length > 0;

    // The box of a number of the type that is named: the value converted to it.
    private static Object __BoxNumber(Object value, String name)
    {
        switch (name)
        {
            case "Int8":    return (Object)(Int8)__ToInt64(value);
            case "UInt8":   return (Object)(UInt8)__ToInt64(value);
            case "Int16":   return (Object)(Int16)__ToInt64(value);
            case "UInt16":  return (Object)(UInt16)__ToInt64(value);
            case "Int32":   return (Object)(Int32)__ToInt64(value);
            case "UInt32":  return (Object)(UInt32)__ToInt64(value);
            case "Int64":   return (Object)__ToInt64(value);
            case "UInt64":  return (Object)__ToUInt64(value);
            case "Char":    return (Object)(Char)__ToInt64(value);
            case "Single":  return (Object)(Single)__ToDouble(value);
            case "Double":  return (Object)__ToDouble(value);
            default:        throw new RuntimeBinderException("'" + name + "' is not a number");
        }
    }
}
