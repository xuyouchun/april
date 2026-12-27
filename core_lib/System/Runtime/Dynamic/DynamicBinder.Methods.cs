/*
 *  System.dll
 *
 *  DynamicBinder: the methods (the call that fits the arguments best, the constructors, Math).
 */

using Collections;
using Reflection;

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// The binder (see DynamicBinder.cs).
public static partial class DynamicBinder
{
    ////////// ////////// ////////// ////////// //////////
    // Methods.

    // The methods of a name that the type and its base types declare, the ones of the type first.
    private static List<Method> __MethodsOf(Type type, String name)
    {
        String key = type.NameInAssembly + "|" + name;

        lock (__cacheLock)
        {
            List<Method>? cached;
            if (__methodCache.TryGetValue(key, out cached))
                return cached;
        }

        List<Method> methods = new List<Method>();

        for (Type? t = type; t != null; t = t.BaseType)
        {
            Array<Method> declared = t.GetMethods(name);
            for (Int32 k = 0; k < declared.Length; k++)
                methods.Add(declared[k]);
        }

        lock (__cacheLock)
        {
            __methodCache[key] = methods;
        }

        return methods;
    }

    // How well an argument fits the type of a parameter: 0 it is the type, 1 it is derived from it, 2 a number that is converted, 3 an interface (not known), 5 the
    // type is Object; -1 when it does not fit.
    private static Int32 __Score(Object? arg, Type? parameter)
    {
        if (parameter == null)
            return -1;

        String name = parameter.NameInAssembly;

        if (arg == null)
            return parameter.IsStruct || parameter.IsEnum || __IsNumberName(name) || name == "Boolean"? -1 : 1;

        Type type = Type.GetType(arg);
        if (type.Equals(parameter))
            return 0;

        if (name == "Object")
            return 5;

        if (__NumberClass(arg) != 0 && __IsNumberName(name))
            return __Widens(type.NameInAssembly).Contains(" " + name + " ")? 2 : -1;

        for (Type? t = type.BaseType; t != null; t = t.BaseType)
        {
            if (t.Equals(parameter))
                return 1;
        }

        return parameter.IsInterface? 3 : -1;
    }

    // The arguments as the method takes them: the numbers are converted to the type of the parameters.
    private static Array<Object?> __Convert(Array<Object?> args, Array<Parameter> parameters)
    {
        Object?[] converted = new Object?[args.Length];

        for (Int32 k = 0; k < args.Length; k++)
            converted[k] = __CoerceTo(args[k], parameters[k].ParameterType);

        return converted;
    }

    // The arguments that are dynamic values (a Dynamic that was boxed as an item of a params array) are the values that they hold.
    private static Array<Object?> __Unwrap(Array<Object?> args)
    {
        for (Int32 k = 0; k < args.Length; k++)
        {
            if (args[k] is System.Dynamic)
            {
                System.Dynamic inner = (System.Dynamic)args[k];
                args[k] = inner.Value;
            }
        }

        return args;
    }

    public static Object? Invoke(Object? target, String name, Array<Object?> args)
    {
        __CheckTarget(target);
        args = __Unwrap(args);

        if (target is IDynamicMembers members)
        {
            Object? result;
            if (members.TryInvokeMember(name, args, out result))
                return result;
        }

        // The methods of a number and of a boolean are not called by the reflection yet.
        if (target is Boolean || __NumberClass(target) != 0)
            return __InvokeValue(target, name, args);

        return __InvokeIn(Type.GetType(target), target, name, args);
    }

    // The call of a static method of a type (Math.Max(d, 1) with a dynamic argument).
    public static Object? InvokeStatic(Type type, String name, Array<Object?> args)
    {
        return __InvokeIn(type, null, name, __Unwrap(args));
    }

    // The object that the constructor that fits the arguments best makes (new Foo(d) with a dynamic argument).
    public static Object NewInstance(Type type, Array<Object?> args)
    {
        return (Object)__InvokeIn(type, null, null, __Unwrap(args));
    }

    // The constructors of a class (not the static one).
    private static List<Method> __ConstructorsOf(Type type)
    {
        String key = type.NameInAssembly + "|.ctor";

        lock (__cacheLock)
        {
            List<Method>? cached;
            if (__methodCache.TryGetValue(key, out cached))
                return cached;
        }

        List<Method> constructors = new List<Method>();
        Array<Method> all = type.GetMethods();
        for (Int32 k = 0; k < all.Length; k++)
        {
            if (all[k].IsConstructor && !all[k].IsStaticConstructor)
                constructors.Add(all[k]);
        }

        lock (__cacheLock)
        {
            __methodCache[key] = constructors;
        }

        return constructors;
    }

    // The generic methods of Math, that the reflection cannot call: Max, Min, Clamp, Abs and Sign of numbers (the type of the result is the type that the numbers
    // are promoted to, as the type argument of the method is).
    private static Boolean __TryMath(String name, Array<Object?> args, out Object? result)
    {
        result = null;

        for (Int32 k = 0; k < args.Length; k++)
        {
            if (__NumberClass(args[k]) == 0)
                return false;
        }

        switch (name)
        {
            case "Max":
            case "Min":
                if (args.Length != 2)
                    return false;

                Boolean first = (Boolean)Binary(name == "Max"? Greater : Less, args[0], args[1]);
                result = __Promote(first? args[0] : args[1], args);
                return true;

            case "Clamp":
                if (args.Length != 3)
                    return false;

                Object? low = (Boolean)Binary(Less, args[0], args[1])? args[1] : args[0];
                Object? clamped = (Boolean)Binary(Greater, low, args[2])? args[2] : low;
                result = __Promote(clamped, args);
                return true;

            case "Abs":
                if (args.Length != 1)
                    return false;

                result = (Boolean)Binary(Less, args[0], (Object?)0)? Unary(Minus, args[0]) : args[0];
                return true;

            case "Sign":
                if (args.Length != 1)
                    return false;

                result = (Object)((Boolean)Binary(Less, args[0], (Object?)0)? -1 : (Boolean)Binary(Greater, args[0], (Object?)0)? 1 : 0);
                return true;
        }

        return false;
    }

    // The number as the number class that the arguments are promoted to.
    private static Object? __Promote(Object? value, Array<Object?> args)
    {
        Int32 widest = 0;
        for (Int32 k = 0; k < args.Length; k++)
        {
            Int32 one = __NumberClass(args[k]);
            if (one > widest)
                widest = one;
        }

        switch (widest)
        {
            case 1: return __BoxNumber(value, "Int32");
            case 2: return __BoxNumber(value, "UInt32");
            case 3: return __BoxNumber(value, "Int64");
            case 4: return __BoxNumber(value, "UInt64");
            case 5: return __BoxNumber(value, "Single");
            default: return __BoxNumber(value, "Double");
        }
    }

    // The call of the method of the name that fits the arguments best (the target is null for a static method); a null name is the constructors of the type.
    private static Object? __InvokeIn(Type type, Object? target, String? name, Array<Object?> args)
    {
        Object? math;
        if (name != null && type.NameInAssembly == "Math" && __TryMath(name, args, out math))
            return math;

        List<Method> candidates = new List<Method>();
        List<Int32> scores = new List<Int32>();

        foreach (Method method in (name == null? __ConstructorsOf(type) : __MethodsOf(type, name)))
        {
            if (method.IsGenericMethod || (name != null && method.IsConstructor))
                continue;

            Array<Parameter> parameters = method.GetParameters();
            if (parameters.Length != args.Length)
                continue;

            Int32 score = 0;
            for (Int32 k = 0; k < args.Length && score >= 0; k++)
            {
                Int32 one = __Score(args[k], parameters[k].ParameterType);
                score = one < 0 || parameters[k].IsRef || parameters[k].IsOut || parameters[k].IsParams? -1 : score + one;
            }

            if (score >= 0)
            {
                candidates.Add(method);
                scores.Add(score);
            }
        }

        // The best one first: the next one is tried when the call says that an argument is not of the type of its parameter.
        while (candidates.Count > 0)
        {
            Int32 best = 0;
            for (Int32 k = 1; k < candidates.Count; k++)
            {
                if (scores[k] < scores[best])
                    best = k;
            }

            Method method = candidates[best];
            candidates.RemoveAt(best);
            scores.RemoveAt(best);

            try
            {
                if (name == null)
                    return Activator.NewInstance(method, __Convert(args, method.GetParameters()));

                return method.Invoke(target, __Convert(args, method.GetParameters()));
            }
            catch (InvalidCastException)
            {
                if (candidates.Count == 0)
                    throw new RuntimeBinderException("The best overload for '" + name + "' does not accept the arguments");
            }
        }

        throw new RuntimeBinderException("'" + type.NameInAssembly + "' does not contain " + (name == null? "a constructor" : "a method '" + name + "'") + " that takes " + args.Length + " arguments");
    }

    // The methods of the values that every type has.
    private static Object? __InvokeValue(Object? target, String name, Array<Object?> args)
    {
        switch (name)
        {
            case "ToString":
                if (args.Length == 0)
                    return Utilities.ObjectUtility.ToString(target);

                if (args.Length == 1 && args[0] is String format)
                    return Utilities.ObjectUtility.Format(target, format);

                break;

            case "Equals":
                if (args.Length == 1)
                    return Binary(Equal, target, args[0]);

                break;

            case "GetHashCode":
                if (args.Length == 0)
                    return Utilities.ObjectUtility.HashOf(target);

                break;

            case "GetType":
                if (args.Length == 0)
                    return Type.GetType(target);

                break;
        }

        throw new RuntimeBinderException("'" + __TypeName(target) + "' does not contain a method '" + name + "' that takes " + args.Length + " arguments");
    }

    // d(args): the value is an object that is called.
    public static Object? Call(Object? target, Array<Object?> args)
    {
        __CheckTarget(target);
        args = __Unwrap(args);

        if (target is IDynamicInvoke function)
        {
            Object? result;
            if (function.TryInvoke(args, out result))
                return result;
        }

        throw new RuntimeBinderException("'" + __TypeName(target) + "' cannot be called as a function with " + args.Length + " arguments");
    }
}
