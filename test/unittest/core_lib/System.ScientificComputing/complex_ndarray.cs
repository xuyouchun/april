// Complex is a number of the generic math (INumberBase): NDArray<Complex> works.

/* EXPECT

(-5, 10)
(4, 6) (6, 8)
(1, 0)
5 (3, 0)
(2.5, 0) (7, 0)
(-4, 3) (10, 5)
True True

*/

import System;
import System.ScientificComputing;

using System;
using System.Numerics;
using System.ScientificComputing;
using System.ScientificComputing.LinearAlgebra;

class Program
{
    static T AbsOf<T>(T value) where T : INumberBase<T> => T.Abs(value);

    static T Make<T, U>(U value) where T : INumberBase<T> where U : INumberBase<U> => T.CreateChecked(value);

    static T Twice<T>(T value) where T : INumberBase<T>
    {
        T result = value;
        result += value;
        return result;
    }

    [EntryPoint]
    public static void Main()
    {
        Complex i = new Complex(0, 1);

        // (1 + 2i)(3 + 4i) = -5 + 10i : a 1 x 1 product.
        NDArray<Complex> a = NDArray<Complex>.FromArray(new Complex[] { new Complex(1, 2) }, 1, 1);
        NDArray<Complex> b = NDArray<Complex>.FromArray(new Complex[] { new Complex(3, 4) }, 1, 1);
        Console.WriteLine(Linalg.MatMul(a, b)[0, 0]);

        NDArray<Complex> x = NDArray<Complex>.FromArray(new Complex[] { new Complex(1, 2), new Complex(3, 4) }, 2);
        NDArray<Complex> y = x + x;
        Console.WriteLine(new Complex(4, 6) + " " + (x + x)[1]);

        Console.WriteLine(Complex.One * 1.0 + Complex.Zero);
        Console.WriteLine(AbsOf(new Complex(3, 4)).Real + " " + AbsOf(new Complex(-3, 0)));

        Complex half = Make<Complex, Double>(2.5);
        Console.WriteLine(half + " " + Twice(new Complex(3.5, 0)));

        Double real = Make<Double, Complex>(new Complex(2, 0));
        // A scalar and an array of structs (the scalar first, and last).
        NDArray<Complex> rotated = NDArray<Complex>.FromArray(new Complex[] { i, 1 }, 2) * new Complex(3, 4);
        NDArray<Complex> shifted = new Complex(5, 5) - NDArray<Complex>.FromArray(new Complex[] { new Complex(-5, 0), 5 }, 2);
        Console.WriteLine(rotated[0] + " " + shifted[0]);

        Console.WriteLine((real == 2) + " " + (Linalg.Trace(NDArray<Complex>.Identity(3)) == new Complex(3, 0)));
    }
}
