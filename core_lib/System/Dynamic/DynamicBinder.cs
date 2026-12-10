/*
 *  System.dll
 *
 *  The runtime binder of `dynamic` (the language dynamic): what a member, a call, an index, an operator or a conversion of a value of the type Dyn is, by the type
 *  that the value has when the program runs.
 */

using Collections;
using Reflection;

namespace Dynamic;

////////// ////////// ////////// ////////// //////////

// The exception of a binding that fails: the member that the object has not, the operator that its type has not, the conversion that is not made.
public class RuntimeBinderException : SystemException
{
    public RuntimeBinderException() { }

    public RuntimeBinderException(String? message) : base(message) { }
}

////////// ////////// ////////// ////////// //////////

// An object that has its own members: the member that is read, written or called is asked from it before the reflection looks at its type (ExpandoObject, a
// document of data).
public interface IDynamicMembers
{
    // Reads a member: false when the object has no member of the name.
    Boolean TryGetMember(String name, out Object? result);

    // Writes a member: false when the object has no member of the name (and cannot have it).
    Boolean TrySetMember(String name, Object? value);

    // Calls a member: false when the object has no method of the name.
    Boolean TryInvokeMember(String name, Array<Object?> args, out Object? result);
}

////////// ////////// ////////// ////////// //////////

// The binder. The members are found by the reflection (the properties, the fields and the methods that the type of the object declares, and those of its base
// types), the operators of the numbers, the strings and the booleans are made here, those of the classes are the methods op_Add, op_Equal, ... that they have. The
// values are boxed, as the reflection takes them (Method.Invoke: the arguments of a number are the box of exactly the type of the parameter, so the numbers are
// converted before the call).
public static class DynamicBinder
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

    private static String __TypeName(Object? value) => value == null? "null" : Type.GetType(value).FullName;

    private static RuntimeBinderException __NoMember(Object? target, String name)
        => new RuntimeBinderException("'" + __TypeName(target) + "' does not contain a definition for '" + name + "'");

    private static void __CheckTarget(Object? target)
    {
        if (target == null)
            throw new RuntimeBinderException("Cannot perform runtime binding on a null reference");
    }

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

        for (Type? type = Type.GetType(target); type != null; type = type.BaseType)
        {
            Property? property = type.GetProperty(name);
            if (property != null && property.CanRead)
                return property.GetValue(target);

            Field? field = type.GetField(name);
            if (field != null)
                return field.GetValue(target);
        }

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

        for (Type? type = Type.GetType(target); type != null; type = type.BaseType)
        {
            Property? property = type.GetProperty(name);
            if (property != null && property.SetMethod != null)
            {
                property.SetValue(target, __CoerceTo(value, property.MemberType));
                return;
            }

            Field? field = type.GetField(name);
            if (field != null)
            {
                field.SetValue(target, __CoerceTo(value, field.MemberType));
                return;
            }
        }

        throw __NoMember(target, name);
    }

    // The value as a member of the type takes it: a number is converted to the type of the member.
    private static Object? __CoerceTo(Object? value, Type? type)
    {
        if (value == null || type == null || __NumberClass(value) == 0)
            return value;

        String name = type.FullName;
        return __IsNumberName(name)? __BoxNumber(value, name) : value;
    }

    ////////// ////////// ////////// ////////// //////////
    // Methods.

    // The methods of a name that the type and its base types declare, the ones of the type first.
    private static List<Method> __MethodsOf(Type type, String name)
    {
        List<Method> methods = new List<Method>();

        for (Type? t = type; t != null; t = t.BaseType)
        {
            Array<Method> declared = t.GetMethods(name);
            for (Int32 k = 0; k < declared.Length; k++)
                methods.Add(declared[k]);
        }

        return methods;
    }

    // How well an argument fits the type of a parameter: 0 it is the type, 1 it is derived from it, 2 a number that is converted, 3 an interface (not known), 5 the
    // type is Object; -1 when it does not fit.
    private static Int32 __Score(Object? arg, Type? parameter)
    {
        if (parameter == null)
            return -1;

        String name = parameter.FullName;

        if (arg == null)
            return parameter.IsStruct || parameter.IsEnum || __IsNumberName(name) || name == "Boolean"? -1 : 1;

        Type type = Type.GetType(arg);
        if (type.Equals(parameter))
            return 0;

        if (name == "Object")
            return 5;

        if (__NumberClass(arg) != 0 && __IsNumberName(name))
            return __Widens(type.FullName).Contains(" " + name + " ")? 2 : -1;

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

    public static Object? Invoke(Object? target, String name, Array<Object?> args)
    {
        __CheckTarget(target);

        if (target is IDynamicMembers members)
        {
            Object? result;
            if (members.TryInvokeMember(name, args, out result))
                return result;
        }

        // The methods of a number and of a boolean are not called by the reflection yet.
        if (target is Boolean || __NumberClass(target) != 0)
            return __InvokeValue(target, name, args);

        List<Method> candidates = new List<Method>();
        List<Int32> scores = new List<Int32>();

        foreach (Method method in __MethodsOf(Type.GetType(target), name))
        {
            if (method.IsGenericMethod || method.IsConstructor)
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
                return method.Invoke(target, __Convert(args, method.GetParameters()));
            }
            catch (InvalidCastException)
            {
                if (candidates.Count == 0)
                    throw new RuntimeBinderException("The best overload for '" + name + "' does not accept the arguments");
            }
        }

        throw new RuntimeBinderException("'" + __TypeName(target) + "' does not contain a method '" + name + "' that takes " + args.Length + " arguments");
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
                throw new RuntimeBinderException("Cannot convert null to '" + type.FullName + "'");

            return default(T);
        }

        if (value is T same)
            return same;

        String name = type.FullName;
        if (__NumberClass(value) != 0 && __IsNumberName(name))
            return (T)__BoxNumber(value, name);

        throw new RuntimeBinderException("Cannot convert type '" + __TypeName(value) + "' to '" + name + "'");
    }

    ////////// ////////// ////////// ////////// //////////
    // Operators.

    private static String __OperatorName(Int32 op)
    {
        switch (op)
        {
            case Add:           return "op_Add";
            case Sub:           return "op_Sub";
            case Mul:           return "op_Mul";
            case Div:           return "op_Div";
            case Mod:           return "op_Mod";
            case BitAnd:        return "op_BitAnd";
            case BitOr:         return "op_BitOr";
            case BitXor:        return "op_BitXor";
            case LeftShift:     return "op_LeftShift";
            case RightShift:    return "op_RightShift";
            case Greater:       return "op_Greater";
            case GreaterEqual:  return "op_GreaterEqual";
            case Less:          return "op_Less";
            case LessEqual:     return "op_LessEqual";
            case Equal:         return "op_Equal";
            case NotEqual:      return "op_NotEqual";
            case Minus:         return "op_Minus";
            case Positive:      return "op_Positive";
            case BitNot:        return "op_BitNot";
            case LogicNot:      return "op_LogicNot";
            default:            return "";
        }
    }

    private static String __OperatorText(Int32 op)
    {
        switch (op)
        {
            case Add:           return "+";
            case Sub:           return "-";
            case Mul:           return "*";
            case Div:           return "/";
            case Mod:           return "%";
            case BitAnd:        return "&";
            case BitOr:         return "|";
            case BitXor:        return "^";
            case LeftShift:     return "<<";
            case RightShift:    return ">>";
            case Greater:       return ">";
            case GreaterEqual:  return ">=";
            case Less:          return "<";
            case LessEqual:     return "<=";
            case Equal:         return "==";
            case NotEqual:      return "!=";
            case Minus:         return "-";
            case Positive:      return "+";
            case BitNot:        return "~";
            case LogicNot:      return "!";
            default:            return "?";
        }
    }

    private static RuntimeBinderException __NoOperator(Int32 op, Object? a, Object? b)
        => new RuntimeBinderException("Operator '" + __OperatorText(op) + "' cannot be applied to operands of type '" + __TypeName(a) + "' and '" + __TypeName(b) + "'");

    // The operator that a class declares (the static method op_Add(A, B)): true when it is called, and its result is given.
    private static Boolean __TryOperator(Int32 op, Object? a, Object? b, out Object? result)
    {
        result = null;
        String name = __OperatorName(op);

        for (Int32 side = 0; side < 2; side++)
        {
            Object? owner = side == 0? a : b;
            if (owner == null || __NumberClass(owner) != 0 || owner is String || owner is Boolean)
                continue;

            Type type = Type.GetType(owner);
            if (type.IsStruct)
                continue;

            Array<Object?> args = new Object?[2];
            args[0] = a;
            args[1] = b;

            foreach (Method method in __MethodsOf(type, name))
            {
                Array<Parameter> parameters = method.GetParameters();
                if (parameters.Length != 2 || __Score(a, parameters[0].ParameterType) < 0 || __Score(b, parameters[1].ParameterType) < 0)
                    continue;

                result = method.Invoke(null, args);
                return true;
            }
        }

        return false;
    }

    public static Object? Binary(Int32 op, Object? a, Object? b)
    {
        Object? custom;
        if (__TryOperator(op, a, b, out custom))
            return custom;

        // The strings: + joins them, the other value is its text.
        if (op == Add && (a is String || b is String))
            return Utilities.ObjectUtility.ToString(a) + Utilities.ObjectUtility.ToString(b);

        Int32 x = __NumberClass(a), y = __NumberClass(b);

        if (op == Equal || op == NotEqual)
        {
            Boolean same;

            if (x != 0 && y != 0)
                same = __Compare(a, b, x, y) == 0;
            else if (a == null || b == null)
                same = a == null && b == null;
            else if (a is String s && b is String t)
                same = s == t;
            else if (a is Boolean p && b is Boolean q)
                same = p == q;
            else
                same = Utilities.ObjectUtility.ReferenceEquals(a, b);

            return (Object)(op == Equal? same : !same);
        }

        if (x != 0 && y != 0)
        {
            switch (op)
            {
                case Greater:       return (Object)(__Compare(a, b, x, y) > 0);
                case GreaterEqual:  return (Object)(__Compare(a, b, x, y) >= 0);
                case Less:          return (Object)(__Compare(a, b, x, y) < 0);
                case LessEqual:     return (Object)(__Compare(a, b, x, y) <= 0);
                default:            return __Arithmetic(op, a, b, x, y);
            }
        }

        if (a is Boolean left && b is Boolean right)
        {
            switch (op)
            {
                case BitAnd:    return (Object)(left & right);
                case BitOr:     return (Object)(left | right);
                case BitXor:    return (Object)(left ^ right);
            }
        }

        throw __NoOperator(op, a, b);
    }

    // The class that the result of an arithmetic operator has (the rules of C#): Double, Single, UInt64 (only with unsigned operands), Int64, UInt32 (with an
    // UInt32), Int32.
    private static Int32 __CommonClass(Object a, Object b, Int32 x, Int32 y)
    {
        if (x == 6 || y == 6)
            return 6;

        if (x == 5 || y == 5)
            return 5;

        if (x == 4 || y == 4)
        {
            if ((x != 4 && __IsSigned(a)) || (y != 4 && __IsSigned(b)))
                return 0;

            return 4;
        }

        if (x == 3 || y == 3)
            return 3;

        if (x == 2 || y == 2)
            return x == 2 && y == 2? 2 : 3;

        return 1;
    }

    private static Int32 __Compare(Object a, Object b, Int32 x, Int32 y)
    {
        Int32 common = __CommonClass(a, b, x, y);

        if (common >= 5)
        {
            Double p = __ToDouble(a), q = __ToDouble(b);
            return p < q? -1 : (p > q? 1 : (p == q? 0 : 2));
        }

        if (common == 4)
        {
            UInt64 p = __ToUInt64(a), q = __ToUInt64(b);
            return p < q? -1 : (p > q? 1 : 0);
        }

        Int64 m = __ToInt64(a), n = __ToInt64(b);
        return m < n? -1 : (m > n? 1 : 0);
    }

    private static Object? __Arithmetic(Int32 op, Object a, Object b, Int32 x, Int32 y)
    {
        Int32 common = __CommonClass(a, b, x, y);

        if (common == 0)
            throw __NoOperator(op, a, b);

        if (op == LeftShift || op == RightShift)
        {
            Int32 count = (Int32)__ToInt64(b);
            if (x == 1)
                return (Object)(op == LeftShift? (Int32)__ToInt64(a) << count : (Int32)__ToInt64(a) >> count);

            if (x == 2)
                return (Object)(op == LeftShift? (UInt32)__ToInt64(a) << count : (UInt32)__ToInt64(a) >> count);

            if (x == 3)
                return (Object)(op == LeftShift? __ToInt64(a) << count : __ToInt64(a) >> count);

            if (x == 4)
                return (Object)(op == LeftShift? __ToUInt64(a) << count : __ToUInt64(a) >> count);

            throw __NoOperator(op, a, b);
        }

        if (common >= 5)
        {
            Double p = __ToDouble(a), q = __ToDouble(b), r;

            switch (op)
            {
                case Add:   r = p + q; break;
                case Sub:   r = p - q; break;
                case Mul:   r = p * q; break;
                case Div:   r = p / q; break;
                case Mod:   r = p % q; break;
                default:    throw __NoOperator(op, a, b);
            }

            return common == 5? (Object)(Single)r : (Object)r;
        }

        if (common == 4)
        {
            UInt64 p = __ToUInt64(a), q = __ToUInt64(b);

            switch (op)
            {
                case Add:       return (Object)(p + q);
                case Sub:       return (Object)(p - q);
                case Mul:       return (Object)(p * q);
                case Div:       return (Object)(p / q);
                case Mod:       return (Object)(p % q);
                case BitAnd:    return (Object)(p & q);
                case BitOr:     return (Object)(p | q);
                case BitXor:    return (Object)(p ^ q);
                default:        throw __NoOperator(op, a, b);
            }
        }

        Int64 m = __ToInt64(a), n = __ToInt64(b), v;

        switch (op)
        {
            case Add:       v = m + n; break;
            case Sub:       v = m - n; break;
            case Mul:       v = m * n; break;
            case Div:       v = m / n; break;
            case Mod:       v = m % n; break;
            case BitAnd:    v = m & n; break;
            case BitOr:     v = m | n; break;
            case BitXor:    v = m ^ n; break;
            default:        throw __NoOperator(op, a, b);
        }

        if (common == 3)
            return (Object)v;

        return common == 2? (Object)(UInt32)v : (Object)(Int32)v;
    }

    public static Object? Unary(Int32 op, Object? a)
    {
        Int32 x = __NumberClass(a);

        if (op == LogicNot && a is Boolean flag)
            return (Object)(!flag);

        if (x != 0)
        {
            switch (op)
            {
                case Positive:
                    return x == 1? (Object)(Int32)__ToInt64(a) : a;

                case Minus:
                    if (x == 1) return (Object)(-(Int32)__ToInt64(a));
                    if (x == 2) return (Object)(-__ToInt64(a));
                    if (x == 3) return (Object)(-__ToInt64(a));
                    if (x >= 5) return x == 5? (Object)(Single)(-__ToDouble(a)) : (Object)(-__ToDouble(a));
                    break;

                case BitNot:
                    if (x == 1) return (Object)(~(Int32)__ToInt64(a));
                    if (x == 2) return (Object)(~(UInt32)__ToInt64(a));
                    if (x == 3) return (Object)(~__ToInt64(a));
                    if (x == 4) return (Object)(~__ToUInt64(a));
                    break;
            }
        }
        else if (a != null && !(a is String) && !(a is Boolean))
        {
            // The operator that a class declares.
            Type type = Type.GetType(a);
            Array<Object?> args = new Object?[1];
            args[0] = a;

            foreach (Method method in __MethodsOf(type, __OperatorName(op)))
            {
                Array<Parameter> parameters = method.GetParameters();
                if (parameters.Length == 1 && __Score(a, parameters[0].ParameterType) >= 0)
                    return method.Invoke(null, args);
            }
        }

        throw new RuntimeBinderException("Operator '" + __OperatorText(op) + "' cannot be applied to an operand of type '" + __TypeName(a) + "'");
    }
}
