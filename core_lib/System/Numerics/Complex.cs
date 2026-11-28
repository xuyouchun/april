/*
 *  System.dll
 *
 *  Complex: a complex number of two Doubles (System.Numerics.Complex).
 */

namespace Numerics;

////////// ////////// ////////// ////////// //////////

// A complex number: the real part and the imaginary part, two Doubles. The functions are the ones of the real numbers, made for the
// plane (Exp, Log, Pow, Sqrt, the trigonometric and the hyperbolic ones). The operators work for a Double and a Complex too.
public struct Complex : IEquatable<Complex>, IEquality, IStringable,
        IAdditionOperators<Complex, Complex, Complex>, ISubtractionOperators<Complex, Complex, Complex>,
        IMultiplyOperators<Complex, Complex, Complex>, IDivisionOperators<Complex, Complex, Complex>,
        IUnaryNegationOperators<Complex, Complex>, IEqualityOperators<Complex, Complex, Boolean>
{
    public Complex(Double real, Double imaginary)
    {
        __real = real;
        __imaginary = imaginary;
    }

    public static Complex Zero => new Complex(0, 0);

    public static Complex One => new Complex(1, 0);

    public static Complex ImaginaryOne => new Complex(0, 1);

    public static Complex NaN => new Complex(Double.NaN, Double.NaN);

    public Double Real => __real;

    public Double Imaginary => __imaginary;

    // The distance from the origin: sqrt(re * re + im * im).
    public Double Magnitude => Math.Hypot(__real, __imaginary);

    // The angle of the number from the axis of the reals, in radians (from -Pi to Pi).
    public Double Phase => Math.Atan2(__imaginary, __real);

    public static Complex FromPolarCoordinates(Double magnitude, Double phase)
        => new Complex(magnitude * Math.Cos(phase), magnitude * Math.Sin(phase));

    public static Double Abs(Complex value) => value.Magnitude;

    public static Complex Conjugate(Complex value) => new Complex(value.__real, -value.__imaginary);

    public static Complex Reciprocal(Complex value) => value.__real == 0 && value.__imaginary == 0? Zero : One / value;

    public static Complex Negate(Complex value) => -value;

    public static Complex Add(Complex left, Complex right) => left + right;

    public static Complex Subtract(Complex left, Complex right) => left - right;

    public static Complex Multiply(Complex left, Complex right) => left * right;

    public static Complex Divide(Complex left, Complex right) => left / right;

    public Boolean IsNaN => Double.IsNaN(__real) || Double.IsNaN(__imaginary);

    public Boolean IsInfinity => Double.IsInfinity(__real) || Double.IsInfinity(__imaginary);

    public Boolean IsFinite => Double.IsFinite(__real) && Double.IsFinite(__imaginary);

    public static Complex operator +(Complex left, Complex right) => new Complex(left.__real + right.__real, left.__imaginary + right.__imaginary);

    public static Complex operator -(Complex left, Complex right) => new Complex(left.__real - right.__real, left.__imaginary - right.__imaginary);

    public static Complex operator -(Complex value) => new Complex(-value.__real, -value.__imaginary);

    public static Complex operator *(Complex left, Complex right)
        => new Complex(left.__real * right.__real - left.__imaginary * right.__imaginary,
                       left.__imaginary * right.__real + left.__real * right.__imaginary);

    // The division of Smith: the scale keeps the numbers from overflowing.
    public static Complex operator /(Complex left, Complex right)
    {
        Double a = left.__real, b = left.__imaginary, c = right.__real, d = right.__imaginary;

        if (Math.Abs(d) < Math.Abs(c))
        {
            Double r = d / c, den = c + d * r;
            return new Complex((a + b * r) / den, (b - a * r) / den);
        }

        Double s = c / d, denominator = d + c * s;
        return new Complex((b + a * s) / denominator, (-a + b * s) / denominator);
    }

    public static Complex operator +(Complex left, Double right) => new Complex(left.__real + right, left.__imaginary);

    public static Complex operator +(Double left, Complex right) => new Complex(left + right.__real, right.__imaginary);

    public static Complex operator -(Complex left, Double right) => new Complex(left.__real - right, left.__imaginary);

    public static Complex operator -(Double left, Complex right) => new Complex(left - right.__real, -right.__imaginary);

    public static Complex operator *(Complex left, Double right) => new Complex(left.__real * right, left.__imaginary * right);

    public static Complex operator *(Double left, Complex right) => new Complex(left * right.__real, left * right.__imaginary);

    public static Complex operator /(Complex left, Double right) => new Complex(left.__real / right, left.__imaginary / right);

    public static Complex operator /(Double left, Complex right) => new Complex(left, 0) / right;

    public static Boolean operator ==(Complex left, Complex right) => left.__real == right.__real && left.__imaginary == right.__imaginary;

    public static Boolean operator !=(Complex left, Complex right) => !(left == right);

    public static implicit operator Complex(Double value) => new Complex(value, 0);

    public static implicit operator Complex(Int32 value) => new Complex((Double)value, 0);

    ////////// ////////// ////////// ////////// //////////
    // Functions

    public static Complex Exp(Complex value)
    {
        Double e = Math.Exp(value.__real);
        return new Complex(e * Math.Cos(value.__imaginary), e * Math.Sin(value.__imaginary));
    }

    // The natural logarithm (the main value).
    public static Complex Log(Complex value) => new Complex(Math.Log(value.Magnitude), value.Phase);

    public static Complex Log(Complex value, Double baseValue) => Log(value) / Math.Log(baseValue);

    public static Complex Log10(Complex value) => Log(value) / Math.Log(10.0);

    public static Complex Pow(Complex value, Complex power)
    {
        if (power == Zero)
            return One;

        if (value == Zero)
            return Zero;

        return Exp(power * Log(value));
    }

    public static Complex Pow(Complex value, Double power) => Pow(value, new Complex(power, 0));

    // The square root (the main value: the real part is not negative).
    public static Complex Sqrt(Complex value)
    {
        if (value.__imaginary == 0)
        {
            if (value.__real >= 0)
                return new Complex(Math.Sqrt(value.__real), 0);

            return new Complex(0, Math.Sqrt(-value.__real));
        }

        Double m = value.Magnitude;
        Double re = Math.Sqrt((m + value.__real) / 2);
        Double im = Math.Sqrt((m - value.__real) / 2);

        return new Complex(re, value.__imaginary < 0? -im : im);
    }

    public static Complex Sin(Complex value)
        => new Complex(Math.Sin(value.__real) * Math.Cosh(value.__imaginary), Math.Cos(value.__real) * Math.Sinh(value.__imaginary));

    public static Complex Cos(Complex value)
        => new Complex(Math.Cos(value.__real) * Math.Cosh(value.__imaginary), -(Math.Sin(value.__real) * Math.Sinh(value.__imaginary)));

    public static Complex Tan(Complex value) => Sin(value) / Cos(value);

    public static Complex Sinh(Complex value)
        => new Complex(Math.Sinh(value.__real) * Math.Cos(value.__imaginary), Math.Cosh(value.__real) * Math.Sin(value.__imaginary));

    public static Complex Cosh(Complex value)
        => new Complex(Math.Cosh(value.__real) * Math.Cos(value.__imaginary), Math.Sinh(value.__real) * Math.Sin(value.__imaginary));

    public static Complex Tanh(Complex value) => Sinh(value) / Cosh(value);

    // asin(z) = -i log(i z + sqrt(1 - z z)).
    public static Complex Asin(Complex value)
    {
        Complex w = ImaginaryOne * value + Sqrt(One - value * value);
        Complex l = Log(w);
        return new Complex(l.__imaginary, -l.__real);
    }

    public static Complex Acos(Complex value)
    {
        Complex a = Asin(value);
        return new Complex(Math.PI / 2 - a.__real, -a.__imaginary);
    }

    // atan(z) = i / 2 log((i + z) / (i - z)).
    public static Complex Atan(Complex value)
    {
        Complex l = Log((ImaginaryOne + value) / (ImaginaryOne - value));
        return new Complex(-l.__imaginary / 2, l.__real / 2);
    }

    ////////// ////////// ////////// ////////// //////////

    public Boolean Equals(Complex other) => this == other;

    public Boolean Equals(Object? obj) => obj is Complex && this == (Complex)obj;

    public Int32 GetHashCode() => __real.GetHashCode() * 31 + __imaginary.GetHashCode();

    // "(1, 2)": the real part and the imaginary part.
    public String ToString() => "(" + __real + ", " + __imaginary + ")";

    public String ToString(String? format) => "(" + __real.ToString(format) + ", " + __imaginary.ToString(format) + ")";

    private Double __real;
    private Double __imaginary;
}
