# The members of the generic math (the operators, the constants, the functions, the conversions) of the floating point types
# (Single, Double): the text that tools/gen_numerics.py writes into core_lib/System/<Type>.cs between the two marks.
# name, the number of the bits, the maximum, the smallest normal number, the smallest number that is larger than 0
FLOAT_TYPES = [
    ('Single', 32, '3.4028234663852886e38',  '1.1754943508222875e-38',  '1.401298464324817e-45'),
    ('Double', 64, '1.7976931348623157e308', '2.2250738585072014e-308', '4.9406564584124654e-324'),
]


def float_members(name, bits, maximum, min_normal, epsilon):
    T = name
    single = bits == 32
    out = []

    # The value as a Double, and a Double as the type.
    def D(x):
        return '(Double)%s' % x if single else x

    def R(x):
        return '(Single)(%s)' % x if single else x

    def add(text):
        out.append(text.strip('\n'))

    d = dict(T=T, max=maximum, minnormal=min_normal, eps=epsilon)

    # --- the operators
    for op in ('+', '-', '*', '/'):
        add('''
    public static %(T)s operator %(op)s(%(T)s left, %(T)s right) => (%(T)s)(left %(op)s right);''' % dict(d, op=op))

    # The remainder of the division (the sign is that of the left value).
    add('''
    public static %(T)s operator %%(%(T)s left, %(T)s right) => %(r)s;''' % dict(d, r=R('Internal.Math_Fmod(%s, %s)' % (D('left'), D('right')))))

    add('''
    public static %(T)s operator +(%(T)s value) => value;

    public static %(T)s operator -(%(T)s value) => (%(T)s)(-value);

    public static %(T)s operator ++(%(T)s value) => (%(T)s)(value + (%(T)s)1);

    public static %(T)s operator --(%(T)s value) => (%(T)s)(value - (%(T)s)1);''' % d)

    for op in ('==', '!=', '<', '>', '<=', '>='):
        add('''
    public static Boolean operator %(op)s(%(T)s left, %(T)s right) => left %(op)s right;''' % dict(d, op=op))

    # --- the constants
    add('''
    public static %(T)s MinValue => (%(T)s)(-%(max)s);

    public static %(T)s MaxValue => (%(T)s)%(max)s;

    public static %(T)s Zero => (%(T)s)0;

    public static %(T)s One => (%(T)s)1;

    public static %(T)s NegativeOne => (%(T)s)(-1);

    public static Int32 Radix => 2;

    public static %(T)s AdditiveIdentity => (%(T)s)0;

    public static %(T)s MultiplicativeIdentity => (%(T)s)1;

    public static %(T)s E => (%(T)s)2.7182818284590452354;

    public static %(T)s Pi => (%(T)s)3.14159265358979323846;

    public static %(T)s Tau => (%(T)s)6.28318530717958647692;

    public static %(T)s Epsilon => (%(T)s)%(eps)s;

    public static %(T)s NaN => (%(T)s)NumberParse.NaNValue();

    public static %(T)s PositiveInfinity => (%(T)s)NumberParse.InfinityValue();

    public static %(T)s NegativeInfinity => (%(T)s)(-NumberParse.InfinityValue());

    public static %(T)s NegativeZero => (%(T)s)((Double)1 / -NumberParse.InfinityValue());''' % d)

    # --- the numbers
    add('''
    public static %(T)s Abs(%(T)s value) => value < (%(T)s)0? (%(T)s)(-value) : (value == (%(T)s)0? (%(T)s)0 : value);

    public static Boolean IsCanonical(%(T)s value) => true;

    public static Boolean IsComplexNumber(%(T)s value) => false;

    public static Boolean IsImaginaryNumber(%(T)s value) => false;

    public static Boolean IsRealNumber(%(T)s value) => value == value;

    public static Boolean IsNaN(%(T)s value) => value != value;

    public static Boolean IsPositiveInfinity(%(T)s value) => value == PositiveInfinity;

    public static Boolean IsNegativeInfinity(%(T)s value) => value == NegativeInfinity;

    public static Boolean IsInfinity(%(T)s value) => value == PositiveInfinity || value == NegativeInfinity;

    public static Boolean IsFinite(%(T)s value) => value == value && value != PositiveInfinity && value != NegativeInfinity;

    public static Boolean IsZero(%(T)s value) => value == (%(T)s)0;

    // The sign bit is set: -0 is negative.
    public static Boolean IsNegative(%(T)s value) => value < (%(T)s)0 || (value == (%(T)s)0 && (Double)1 / %(v)s < 0);

    public static Boolean IsPositive(%(T)s value) => !IsNegative(value);

    public static Boolean IsNormal(%(T)s value) => IsFinite(value) && Abs(value) >= (%(T)s)%(minnormal)s;

    public static Boolean IsSubnormal(%(T)s value) => IsFinite(value) && value != (%(T)s)0 && Abs(value) < (%(T)s)%(minnormal)s;

    public static Boolean IsInteger(%(T)s value) => IsFinite(value) && Truncate(value) == value;

    public static Boolean IsEvenInteger(%(T)s value) => IsInteger(value) && Internal.Math_Fmod(%(v)s, 2) == 0;

    public static Boolean IsOddInteger(%(T)s value) => IsInteger(value) && Internal.Math_Fmod(%(v)s, 2) != 0;

    // The sign of the value; NaN has none.
    public static Int32 Sign(%(T)s value)
    {
        if (value != value)
            throw new ArgumentException();

        return value < (%(T)s)0? -1 : (value > (%(T)s)0? 1 : 0);
    }

    // The value that has the larger absolute value; NaN if one of them is NaN.
    public static %(T)s MaxMagnitude(%(T)s x, %(T)s y)
    {
        %(T)s ax = Abs(x), ay = Abs(y);

        if (ax > ay || ax != ax)
            return x;

        if (ax == ay)
            return IsNegative(x)? y : x;

        return y;
    }

    public static %(T)s MaxMagnitudeNumber(%(T)s x, %(T)s y)
    {
        %(T)s ax = Abs(x), ay = Abs(y);

        if (ax > ay || ay != ay)
            return x;

        if (ax == ay)
            return IsNegative(x)? y : x;

        return y;
    }

    public static %(T)s MinMagnitude(%(T)s x, %(T)s y)
    {
        %(T)s ax = Abs(x), ay = Abs(y);

        if (ax < ay || ax != ax)
            return x;

        if (ax == ay)
            return IsNegative(x)? x : y;

        return y;
    }

    public static %(T)s MinMagnitudeNumber(%(T)s x, %(T)s y)
    {
        %(T)s ax = Abs(x), ay = Abs(y);

        if (ax < ay || ay != ay)
            return x;

        if (ax == ay)
            return IsNegative(x)? x : y;

        return y;
    }

    public static %(T)s CopySign(%(T)s value, %(T)s sign) => %(r_copysign)s;''' % dict(
        d, v=D('value'), r_copysign=R('Internal.Math_CopySign(%s, %s)' % (D('value'), D('sign')))))

    # --- the rounding
    add('''
    public static %(T)s Ceiling(%(T)s x) => %(ceil)s;

    public static %(T)s Floor(%(T)s x) => %(floor)s;

    public static %(T)s Round(%(T)s x) => %(round)s;

    public static %(T)s Truncate(%(T)s x) => %(trunc)s;''' % dict(
        d, ceil=R('Internal.Math_Ceiling(%s)' % D('x')), floor=R('Internal.Math_Floor(%s)' % D('x')),
        round=R('Internal.Math_Round(%s)' % D('x')), trunc=R('Internal.Math_Truncate(%s)' % D('x'))))

    # --- the functions
    def fn1(method, native):
        return '''
    public static %(T)s %(m)s(%(T)s x) => %(r)s;''' % dict(d, m=method, r=R('Internal.%s(%s)' % (native, D('x'))))

    for method, native in (('Exp', 'Math_Exp'), ('Exp2', 'Math_Exp2'), ('Log', 'Math_Log'), ('Log2', 'Math_Log2'),
                           ('Log10', 'Math_Log10'), ('Cbrt', 'Math_Cbrt'), ('Sqrt', 'Math_Sqrt'),
                           ('Sin', 'Math_Sin'), ('Cos', 'Math_Cos'), ('Tan', 'Math_Tan'),
                           ('Asin', 'Math_Asin'), ('Acos', 'Math_Acos'), ('Atan', 'Math_Atan'),
                           ('Sinh', 'Math_Sinh'), ('Cosh', 'Math_Cosh'), ('Tanh', 'Math_Tanh'),
                           ('Asinh', 'Math_Asinh'), ('Acosh', 'Math_Acosh'), ('Atanh', 'Math_Atanh')):
        add(fn1(method, native))

    add('''
    public static %(T)s Exp10(%(T)s x) => %(exp10)s;

    public static %(T)s Log(%(T)s x, %(T)s newBase) => %(logb)s;

    public static %(T)s Pow(%(T)s x, %(T)s y) => %(pow)s;

    public static %(T)s Hypot(%(T)s x, %(T)s y) => %(hypot)s;

    public static %(T)s Atan2(%(T)s y, %(T)s x) => %(atan2)s;

    public static %(T)s Ieee754Remainder(%(T)s left, %(T)s right) => %(rem)s;

    public static %(T)s FusedMultiplyAdd(%(T)s left, %(T)s right, %(T)s addend)
        => %(fma)s;

    // The n-th root: a negative value has a root when n is odd.
    public static %(T)s RootN(%(T)s x, Int32 n)
    {
        if (n == 0)
            return NaN;

        if (x < (%(T)s)0)
        {
            if ((n & 1) == 0)
                return NaN;

            return (%(T)s)(-%(rootpos)s);
        }

        return %(rootpos2)s;
    }

    // The exponent of the value (the base 2 logarithm, rounded down). 0 has the lowest Int32, NaN and the infinities the highest.
    public static Int32 ILogB(%(T)s x)
    {
        if (x != x || IsInfinity(x))
            return 2147483647;

        if (x == (%(T)s)0)
            return -2147483647 - 1;

        Double a = %(a)s;
        Int32 e = (Int32)Internal.Math_Floor(Internal.Math_Log2(a));

        // The logarithm can be rounded up to an integer when the value is just below a power of 2.
        if (Internal.Math_Exp2(e) > a)
            e--;
        else if (Internal.Math_Exp2(e + 1) <= a)
            e++;

        return e;
    }

    // x * 2^n.
    public static %(T)s ScaleB(%(T)s x, Int32 n)
    {
        Int32 half = n / 2;
        return %(scale)s;
    }

    // The value that is nearest to x and larger (smaller) than it.
    public static %(T)s BitIncrement(%(T)s x) => %(inc)s;

    public static %(T)s BitDecrement(%(T)s x) => %(dec)s;''' % dict(
        d,
        exp10=R('Internal.Math_Exp2(%s * 3.3219280948873623478703194294894)' % D('x')),
        logb=R('Internal.Math_Log(%s) / Internal.Math_Log(%s)' % (D('x'), D('newBase'))),
        pow=R('Internal.Math_Pow(%s, %s)' % (D('x'), D('y'))),
        hypot=R('Internal.Math_Hypot(%s, %s)' % (D('x'), D('y'))),
        atan2=R('Internal.Math_Atan2(%s, %s)' % (D('y'), D('x'))),
        rem=R('Internal.Math_Remainder(%s, %s)' % (D('left'), D('right'))),
        fma=R('Internal.Math_Fma(%s, %s, %s)' % (D('left'), D('right'), D('addend'))),
        rootpos=R('Internal.Math_Pow(%s, (Double)1 / n)' % D('-x')),
        rootpos2=R('Internal.Math_Pow(%s, (Double)1 / n)' % D('x')),
        a=D('Abs(x)'),
        scale=R('%s * Internal.Math_Exp2(half) * Internal.Math_Exp2(n - half)' % D('x')),
        inc=('__Step(x, true)' if single else 'Internal.Math_NextAfter(x, PositiveInfinity)'),
        dec=('__Step(x, false)' if single else 'Internal.Math_NextAfter(x, NegativeInfinity)')))

    if single:
        add('''
    // The next (previous) Single: the step is a power of 2 that is that of the exponent of the value, in a Double that holds it.
    private static Single __Step(Single x, Boolean up)
    {
        if (x != x || (up && x == PositiveInfinity) || (!up && x == NegativeInfinity))
            return x;

        if (x == 0)
            return up? Epsilon : -Epsilon;

        Double a = (Double)Abs(x);
        Int32 e = ILogB(x);
        Double ulp = Internal.Math_Exp2(e < -126? -149 : e - 23);

        // Away from zero the step is the one of the exponent; towards zero from a power of 2 it is half of it.
        Boolean away = (x > 0) == up;
        if (!away && a == Internal.Math_Exp2(e) && e > -126)
            ulp = ulp / 2;

        return (Single)(away? (Double)x + (x > 0? ulp : -ulp) : (Double)x - (x > 0? ulp : -ulp));
    }''')

    # --- the conversions from and to the other numbers (see Numerics.FloatConversions)
    for mode in ('Checked', 'Saturating', 'Truncating'):
        add("""
    public static Boolean TryConvertFrom%(mode)s<TOther>(TOther value, out %(T)s result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Double number;

        if (!Numerics.FloatConversions.TryRead(value, out number))
        {
            result = (%(T)s)0;
            return false;
        }

        result = (%(T)s)number;
        return true;
    }

    public static Boolean TryConvertTo%(mode)s<TTarget>(%(T)s value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => Numerics.FloatConversions.TryWrite<TTarget>((Double)value, Numerics.FloatConversions.%(mode)s, out result);""" % dict(d, mode=mode))

    return '\n\n'.join(out)
