#! /usr/bin/python

# Writes core_lib/System.ScientificComputing/Language/SciComplex.cs: the overloads of the operators and the functions of the language `sci` for Complex.

import io

C = 'Complex'
CA = 'NDArray<Complex>'
DA = 'NDArray<Double>'

out = []
w = out.append

w('''/*
 *  System.ScientificComputing.dll
 *
 *  Sci (the part for complex numbers): the values of the language `sci` are also Complex and NDArray<Complex> (1i, 3 + 2i, [1, 2i; 3, 4]). The operators and the functions
 *  of Sci.cs have the overloads of them: a Double is taken as a Complex where the other operand is one (the conversion of Complex), an NDArray<Double> by the overloads that
 *  make it an NDArray<Complex>. The result is Complex only when an operand is: 1 + 2 is a Double, as it was.
 *
 *  Made by tools/gen_sci_complex.py: change the script, not this file.
 */

import System;

using System;
using System.Numerics;
using System.ScientificComputing.LinearAlgebra;
using System.ScientificComputing.Signal;

public static partial class Sci
{
    ////////// The values

    // 2i
    public static Complex ImaginaryNumber(Double x) => new Complex(0.0, x);

    public static NDArray<Complex> V(Complex x) => NDArray<Complex>.FromArray(new Complex[] { x }, 1);

    public static NDArray<Complex> V(NDArray<Complex> a) => a;

    // The items of a row of a literal when some are complex and some are real: all are complex.
    public static NDArray<Complex> HCat(params Object[] items) => __HCat<Complex>(__Complexes(items));

    public static NDArray<Complex> VCat(params Object[] rows) => __VCat<Complex>(__Complexes(rows));

    public static NDArray<Complex> HCat(params NDArray<Complex>[] items) => __HCat<Complex>(items);

    public static NDArray<Complex> VCat(params NDArray<Complex>[] rows) => __VCat<Complex>(rows);

    public static NDArray<Double> HCat(params NDArray<Double>[] items) => __HCat<Double>(items);

    public static NDArray<Double> VCat(params NDArray<Double>[] rows) => __VCat<Double>(rows);

    ////////// The operators: the ones of the library by the type of the operands (a Double is a Complex when the other is)
''')


def mixed(name, arrays=True):
    """The four overloads that have an NDArray<Double> or a Complex with it (two arrays: when the operator takes two arrays)."""
    if arrays:
        w('    public static %s %s(%s a, %s b) => %s(a, __C(b));' % (CA, name, CA, DA, name))
        w('    public static %s %s(%s a, %s b) => %s(__C(a), b);' % (CA, name, DA, CA, name))
    w('    public static %s %s(%s a, %s b) => %s(__C(a), b);' % (CA, name, DA, C, name))
    w('    public static %s %s(%s a, %s b) => %s(a, __C(b));' % (CA, name, C, DA, name))


def simple(name, op):
    w('    public static %s %s(%s a, %s b) => a %s b;' % (C, name, C, C, op))
    w('    public static %s %s(%s a, %s b) => a %s b;' % (CA, name, CA, C, op))
    w('    public static %s %s(%s a, %s b) => a %s b;' % (CA, name, C, CA, op))
    w('    public static %s %s(%s a, %s b) => a %s b;' % (CA, name, CA, CA, op))
    mixed(name)
    w('')


simple('Add', '+')
simple('Sub', '-')
simple('EMul', '*')
simple('EDiv', '/')

w('    public static Complex Neg(Complex a) => -a;')
w('    public static NDArray<Complex> Neg(NDArray<Complex> a) => -a;')
w('')

# .^
w('    public static Complex EPow(Complex a, Complex b) => __Pow(a, b);')
w('    public static NDArray<Complex> EPow(NDArray<Complex> a, Complex b) => __Map(a, x => __Pow(x, b));')
w('    public static NDArray<Complex> EPow(Complex a, NDArray<Complex> b) => __Map(b, x => __Pow(a, x));')
w('    public static NDArray<Complex> EPow(NDArray<Complex> a, NDArray<Complex> b) => __Zip(a, b, (x, y) => __Pow(x, y), ".^");')
mixed('EPow')
w('')

# * / \ ^
w('    public static Complex Times(Complex a, Complex b) => a * b;')
w('    public static NDArray<Complex> Times(NDArray<Complex> a, Complex b) => a * b;')
w('    public static NDArray<Complex> Times(Complex a, NDArray<Complex> b) => a * b;')
w('''
    public static NDArray<Complex> Times(NDArray<Complex> a, NDArray<Complex> b)
    {
        if (a.Rank == 1 && b.Rank == 1)
            throw new ArgumentException("the product of two vectors: use dot(a, b) for the dot product, or .* for the items");

        return Linalg.MatMul(a, b);
    }
''')
mixed('Times')
w('')

w('    public static Complex Divide(Complex a, Complex b) => a / b;')
w('    public static NDArray<Complex> Divide(NDArray<Complex> a, Complex b) => a / b;')
w('''
    public static NDArray<Complex> Divide(Complex a, NDArray<Complex> b)
    {
        throw new ArgumentException("a number / an array: use ./ for the items");
    }

    public static NDArray<Complex> Divide(NDArray<Complex> a, NDArray<Complex> b)
    {
        throw new ArgumentException("an array / an array: use ./ for the items, or \\\\ to solve a system");
    }
''')
mixed('Divide')
w('')

w('    public static Complex LDiv(Complex a, Complex b) => b / a;')
w('    public static NDArray<Complex> LDiv(Complex a, NDArray<Complex> b) => b / a;')
w('    public static NDArray<Complex> LDiv(NDArray<Complex> a, NDArray<Complex> b) => Linalg.Solve(a, b);')
w('''
    public static NDArray<Complex> LDiv(NDArray<Complex> a, Complex b)
    {
        throw new ArgumentException("an array \\\\ a number: the system needs an array on the right");
    }
''')
mixed('LDiv')
w('')

w('    public static Complex Power(Complex a, Complex b) => __Pow(a, b);')
w('''
    public static NDArray<Complex> Power(NDArray<Complex> a, Complex b)
    {
        if (b.Imaginary != 0.0)
            throw new ArgumentException("A ^ n needs a whole number: use .^ for the items");

        Int32 n = __Int(b.Real);

        if (n < 0 || a.Rank != 2 || a.Rows != a.Columns)
            throw new ArgumentException("A ^ n needs a square matrix and a whole number that is not negative: use .^ for the items");

        NDArray<Complex> result = NDArray<Complex>.Identity(a.Rows);
        NDArray<Complex> base_ = a;

        while (n > 0)
        {
            if ((n & 1) == 1)
                result = Linalg.MatMul(result, base_);

            n >>= 1;
            if (n > 0)
                base_ = Linalg.MatMul(base_, base_);
        }

        return result;
    }

    public static NDArray<Complex> Power(Complex a, NDArray<Complex> b)
    {
        throw new ArgumentException("a number ^ an array: use .^ for the items");
    }
''')
mixed('Power', False)
w('')

w('''    // A' is the conjugate transpose (the conjugate of a number), A.' the transpose.
    public static Complex T(Complex a) => __Conj(a);

    public static NDArray<Complex> T(NDArray<Complex> a) => __Map(a.Transpose(), x => __Conj(x));

    public static Double Tp(Double a) => a;

    public static NDArray<Double> Tp(NDArray<Double> a) => a.Transpose();

    public static Complex Tp(Complex a) => a;

    public static NDArray<Complex> Tp(NDArray<Complex> a) => a.Transpose();

    ////////// The comparisons: complex numbers are equal or not (they have no order)
''')

for name, neg in (('Eq', 'false'), ('Ne', 'true')):
    w('    public static Boolean %s(Complex a, Complex b) => %sa == b;' % (name, '!(' if False else ''))
w('')
# replace the two scalar lines above by the right ones
out[-3:] = [
    '    public static Boolean Eq(Complex a, Complex b) => a == b;',
    '    public static Boolean Ne(Complex a, Complex b) => a != b;',
    '',
]

for name, neg in (('Eq', 'false'), ('Ne', 'true')):
    w('    public static NDArray<Double> %s(NDArray<Complex> a, NDArray<Complex> b) => __Same(%s, a, b);' % (name, neg))
    w('    public static NDArray<Double> %s(NDArray<Complex> a, Complex b) => __Same(%s, a, b, false);' % (name, neg))
    w('    public static NDArray<Double> %s(Complex a, NDArray<Complex> b) => __Same(%s, b, a, true);' % (name, neg))
    w('    public static NDArray<Double> %s(NDArray<Complex> a, NDArray<Double> b) => %s(a, __C(b));' % (name, name))
    w('    public static NDArray<Double> %s(NDArray<Double> a, NDArray<Complex> b) => %s(__C(a), b);' % (name, name))
    w('    public static NDArray<Double> %s(NDArray<Double> a, Complex b) => %s(__C(a), b);' % (name, name))
    w('    public static NDArray<Double> %s(Complex a, NDArray<Double> b) => %s(a, __C(b));' % (name, name))
    w('')

w('''    public static Boolean isequal(Complex a, Complex b) => a == b;

    public static Boolean isequal(NDArray<Complex> a, NDArray<Complex> b)
    {
        if (!__SameShape(a, b))
            return false;

        Complex[] x = a.ToArray();
        Complex[] y = b.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
        {
            if (x[k] != y[k])
                return false;
        }

        return true;
    }

    public static Boolean isequal(NDArray<Complex> a, NDArray<Double> b) => isequal(a, __C(b));

    public static Boolean isequal(NDArray<Double> a, NDArray<Complex> b) => isequal(__C(a), b);

    ////////// The statements and the functions

    public static Void print(Complex x) => Console.WriteLine(x);

    public static Complex[] Items(Complex a) => new Complex[] { a };

    ////////// The functions of numbers and arrays of Complex
''')

for name, expr in (('sin', 'Complex.Sin(x)'), ('cos', 'Complex.Cos(x)'), ('tan', 'Complex.Tan(x)'), ('asin', 'Complex.Asin(x)'),
                   ('acos', 'Complex.Acos(x)'), ('atan', 'Complex.Atan(x)'), ('sinh', 'Complex.Sinh(x)'), ('cosh', 'Complex.Cosh(x)'),
                   ('tanh', 'Complex.Tanh(x)'), ('exp', 'Complex.Exp(x)'), ('log', 'Complex.Log(x)'), ('log2', 'Complex.Log(x) / Math.Log(2.0)'),
                   ('log10', 'Complex.Log10(x)'), ('sqrt', 'Complex.Sqrt(x)'), ('conj', '__Conj(x)')):
    w('    public static Complex %s(Complex x) => %s;' % (name, expr))
    w('    public static NDArray<Complex> %s(NDArray<Complex> a) => __Map(a, x => %s);' % (name, expr))

w('''
    // abs, real, imag, arg: Double.
    public static Double abs(Complex x) => x.Magnitude;
    public static NDArray<Double> abs(NDArray<Complex> a) => __Part(a, 0);

    public static Double real(Double x) => x;
    public static Double real(Complex x) => x.Real;
    public static NDArray<Double> real(NDArray<Double> a) => a;
    public static NDArray<Double> real(NDArray<Complex> a) => __Part(a, 1);

    public static Double imag(Double x) => 0.0;
    public static Double imag(Complex x) => x.Imaginary;
    public static NDArray<Double> imag(NDArray<Double> a) => NDArray<Double>.FromArray(new Double[a.Length], a.Shape);
    public static NDArray<Double> imag(NDArray<Complex> a) => __Part(a, 2);

    public static Double arg(Double x) => Math.Atan2(0.0, x);
    public static Double arg(Complex x) => x.Phase;
    public static NDArray<Double> arg(NDArray<Double> a) => __Part(__C(a), 3);
    public static NDArray<Double> arg(NDArray<Complex> a) => __Part(a, 3);

    public static Double conj(Double x) => x;
    public static NDArray<Double> conj(NDArray<Double> a) => a;

    // complex(re, im)
    public static Complex complex(Double re, Double im) => new Complex(re, im);

    public static NDArray<Complex> complex(NDArray<Double> re, NDArray<Double> im)
    {
        Double[] x = __Same(re, im);
        Double[] y = im.ToArray();
        Complex[] items = new Complex[x.Length];

        for (Int32 k = 0; k < x.Length; k++)
            items[k] = new Complex(x[k], y[k]);

        return NDArray<Complex>.FromArray(items, re.Shape);
    }

    public static NDArray<Complex> complex(NDArray<Double> re, Double im) => complex(re, __Fill(re, im));

    public static NDArray<Complex> complex(Double re, NDArray<Double> im) => complex(__Fill(im, re), im);

    public static Complex sum(NDArray<Complex> a) => a.Sum();

    public static NDArray<Complex> sum(NDArray<Complex> a, Double axis) => a.Sum(__Int(axis));

    public static Complex mean(NDArray<Complex> a) => a.Mean();

    // The length of a vector, of a matrix (the square root of the sum of the squares of the magnitudes of the items).
    public static Double norm(NDArray<Complex> a)
    {
        Complex[] items = a.ToArray();
        Double total = 0.0;

        for (Int32 k = 0; k < items.Length; k++)
        {
            Double m = items[k].Magnitude;
            total += m * m;
        }

        return Math.Sqrt(total);
    }

    // The dot product conjugates its first vector.
    public static Complex dot(NDArray<Complex> a, NDArray<Complex> b)
    {
        Complex[] x = __Same(a, b);
        Complex[] y = b.ToArray();
        Complex total = Complex.Zero;

        for (Int32 k = 0; k < x.Length; k++)
            total += __Conj(x[k]) * y[k];

        return total;
    }

    public static Complex det(NDArray<Complex> a) => Linalg.Determinant(a);

    public static NDArray<Complex> inv(NDArray<Complex> a) => Linalg.Inverse(a);

    public static Complex trace(NDArray<Complex> a) => Linalg.Trace(a);

    public static NDArray<Complex> solve(NDArray<Complex> a, NDArray<Complex> b) => Linalg.Solve(a, b);

    public static NDArray<Complex> transpose(NDArray<Complex> a) => a.Transpose();

    // The discrete Fourier transform of a vector, and its inverse.
    public static NDArray<Complex> fft(NDArray<Complex> a) => Fft.Forward(a);

    public static NDArray<Complex> fft(NDArray<Double> a) => Fft.Forward(__C(a));

    public static NDArray<Complex> ifft(NDArray<Complex> a) => Fft.Inverse(a);

    public static NDArray<Complex> ifft(NDArray<Double> a) => Fft.Inverse(__C(a));

    ////////// What the methods use

    // The conjugate (the imaginary part of a real number stays 0, not -0).
    private static Complex __Conj(Complex x) => new Complex(x.Real, x.Imaginary == 0.0? 0.0 : -x.Imaginary);

    // A power: a whole number of a few multiplications (so that (3 + 4i) ^ 2 is -7 + 24i), the others by the polar form.
    private static Complex __Pow(Complex a, Complex b)
    {
        if (b.Imaginary == 0.0 && b.Real == Math.Floor(b.Real) && Math.Abs(b.Real) <= 64.0)
        {
            Int32 n = (Int32)Math.Abs(b.Real);
            Complex result = Complex.One;
            Complex factor = a;

            while (n > 0)
            {
                if ((n & 1) == 1)
                    result = result * factor;

                n >>= 1;
                if (n > 0)
                    factor = factor * factor;
            }

            return b.Real < 0.0? Complex.One / result : result;
        }

        return Complex.Pow(a, b);
    }

    // The array of Complex that has the items of an array of Double.
    internal static NDArray<Complex> __C(NDArray<Double> a)
    {
        Double[] x = a.ToArray();
        Complex[] items = new Complex[x.Length];

        for (Int32 k = 0; k < x.Length; k++)
            items[k] = new Complex(x[k], 0.0);

        return NDArray<Complex>.FromArray(items, a.Shape);
    }

    // An array of the shape of `a` that has `value` in all its items.
    private static NDArray<Double> __Fill(NDArray<Double> a, Double value)
    {
        Double[] items = new Double[a.Length];

        for (Int32 k = 0; k < items.Length; k++)
            items[k] = value;

        return NDArray<Double>.FromArray(items, a.Shape);
    }

    // The items of a row of a literal, as arrays of Complex: real ones, complex ones, and numbers are the items.
    private static NDArray<Complex>[] __Complexes(Object[] items)
    {
        NDArray<Complex>[] result = new NDArray<Complex>[items.Length];

        for (Int32 k = 0; k < items.Length; k++)
        {
            Object item = items[k];

            if (item is NDArray<Complex>)
                result[k] = (NDArray<Complex>)item;
            else if (item is NDArray<Double>)
                result[k] = __C((NDArray<Double>)item);
            else
                throw new ArgumentException("an item of a literal is a number, a vector or a matrix");
        }

        return result;
    }

    private static NDArray<Complex> __Map(NDArray<Complex> a, Func<Complex, Complex> f)
    {
        Complex[] items = a.ToArray();

        for (Int32 k = 0; k < items.Length; k++)
            items[k] = f(items[k]);

        return NDArray<Complex>.FromArray(items, a.Shape);
    }

    private static NDArray<Complex> __Zip(NDArray<Complex> a, NDArray<Complex> b, Func<Complex, Complex, Complex> f, String op)
    {
        if (!__SameShape(a, b))
            throw new ArgumentException("the arrays of " + op + " have not the same shape");

        Complex[] x = a.ToArray();
        Complex[] y = b.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
            x[k] = f(x[k], y[k]);

        return NDArray<Complex>.FromArray(x, a.Shape);
    }

    // A part of the items, as an array of Double: 0 the magnitude, 1 the real part, 2 the imaginary part, 3 the phase.
    private static NDArray<Double> __Part(NDArray<Complex> a, Int32 part)
    {
        Complex[] items = a.ToArray();
        Double[] result = new Double[items.Length];

        for (Int32 k = 0; k < items.Length; k++)
        {
            switch (part)
            {
                case 0:     result[k] = items[k].Magnitude;     break;
                case 1:     result[k] = items[k].Real;          break;
                case 2:     result[k] = items[k].Imaginary;     break;
                default:    result[k] = items[k].Phase;         break;
            }
        }

        return NDArray<Double>.FromArray(result, a.Shape);
    }

    private static Boolean __SameShape(NDArray<Complex> a, NDArray<Complex> b)
    {
        Int32[] shape = a.Shape;
        Int32[] other = b.Shape;

        if (shape.Length != other.Length)
            return false;

        for (Int32 k = 0; k < shape.Length; k++)
        {
            if (shape[k] != other[k])
                return false;
        }

        return true;
    }

    private static Complex[] __Same(NDArray<Complex> a, NDArray<Complex> b)
    {
        if (!__SameShape(a, b))
            throw new ArgumentException("the arrays have not the same shape");

        return a.ToArray();
    }

    // The mask (1 and 0) of the items that are equal (or are not).
    private static NDArray<Double> __Same(Boolean not_equal, NDArray<Complex> a, NDArray<Complex> b)
    {
        Complex[] x = __Same(a, b);
        Complex[] y = b.ToArray();
        Double[] result = new Double[x.Length];

        for (Int32 k = 0; k < x.Length; k++)
            result[k] = ((x[k] == y[k]) != not_equal)? 1.0 : 0.0;

        return NDArray<Double>.FromArray(result, a.Shape);
    }

    private static NDArray<Double> __Same(Boolean not_equal, NDArray<Complex> a, Complex number, Boolean unused)
    {
        Complex[] x = a.ToArray();
        Double[] result = new Double[x.Length];

        for (Int32 k = 0; k < x.Length; k++)
            result[k] = ((x[k] == number) != not_equal)? 1.0 : 0.0;

        return NDArray<Double>.FromArray(result, a.Shape);
    }
}
''')

# The names of the functions of the language are written in lower case above (as the users write them); the methods of the class are in Pascal case.
import re
NAMES = ('sin cos tan asin acos atan sinh cosh tanh exp log log2 log10 sqrt abs floor ceil round atan2 sum mean min max norm dot det inv trace solve '
         'transpose rows cols len zeros ones eye linspace range print copy any all find isequal real imag conj arg complex fft ifft').split()
SPECIAL = {'linspace': 'LinSpace', 'isequal': 'IsEqual', 'complex': 'MakeComplex'}
PATTERN = re.compile(r'(?<![\w.])(%s)(?=(<T>)?\()' % '|'.join(NAMES))


def pascal(m):
    n = m.group(1)
    return SPECIAL.get(n, n[0].upper() + n[1:])


def rename(line):
    if line.lstrip().startswith('//') or 'throw' in line:
        return line
    return PATTERN.sub(pascal, line)


text = '\n'.join(rename(line) for line in '\n'.join(out).split('\n'))
io.open(r'C:\work\dev\april\core_lib\System.ScientificComputing\Language\SciComplex.cs', 'w', encoding='utf-8', newline='').write(text)
print(len(out))
