/*
 *  System.dll
 *
 *  DynamicBinder: the operators.
 */

using Collections;
using Reflection;

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// The binder (see DynamicBinder.cs).
public static partial class DynamicBinder
{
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

        // An ordering that has a null is false (`d is > 3`, `case < 0:` of a value that is null do not match).
        if (op >= Greater && op <= LessEqual && (a == null || b == null))
            return (Object)false;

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

        if (op >= Greater && op <= LessEqual && a is String && b is String)
        {
            Int32 order = ((String)a).CompareTo((String)b);
            switch (op)
            {
                case Greater:       return (Object)(order > 0);
                case GreaterEqual:  return (Object)(order >= 0);
                case Less:          return (Object)(order < 0);
                default:            return (Object)(order <= 0);
            }
        }

        // A number that is ordered against what is not a number is false (`case > 1:` of a string does not match).
        if (op >= Greater && op <= LessEqual && (x != 0 || y != 0))
            return (Object)false;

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
