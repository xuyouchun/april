// The eigenvalues and the eigenvectors of a matrix of Complex numbers.

/* EXPECT

True True
True True True
True 12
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
    static NDArray<Complex> Random(Int32 n, Double seed)
    {
        NDArray<Complex> a = new NDArray<Complex>(n, n);
        for (Int32 i = 0; i < n; i++)
            for (Int32 j = 0; j < n; j++)
                a[i, j] = new Complex(Math.Sin(seed + i * 7 + j * 3 + 1), Math.Cos(seed + i * 2 - j * 5 + 2));

        return a;
    }

    // The largest |A v - lambda v| over the eigenvalues, and the largest error of the length of a vector.
    static Double Residual(NDArray<Complex> a, ComplexEigenvalues e, out Double lengthError)
    {
        Int32 n = e.Count;
        Double worst = 0;
        lengthError = 0;

        for (Int32 k = 0; k < n; k++)
        {
            NDArray<Complex> v = e.Vector(k);
            Complex lambda = e.Values[k];
            Double length = 0;

            for (Int32 i = 0; i < n; i++)
            {
                Complex s = Complex.Zero;
                for (Int32 j = 0; j < n; j++)
                    s += a[i, j] * v[j];

                worst = Math.Max(worst, (s - lambda * v[i]).Magnitude);
                length += v[i].Magnitude * v[i].Magnitude;
            }

            lengthError = Math.Max(lengthError, Math.Abs(length - 1));
        }

        return worst;
    }

    static Boolean Has(ComplexEigenvalues e, Complex value, Double tolerance)
    {
        for (Int32 k = 0; k < e.Count; k++)
        {
            if ((e.Values[k] - value).Magnitude < tolerance)
                return true;
        }

        return false;
    }

    [EntryPoint]
    public static void Main()
    {
        Complex i = new Complex(0, 1);

        // The cyclic matrix: the cube roots of 1.
        NDArray<Complex> cyclic = NDArray<Complex>.FromArray(new Complex[] { 0, 0, 1, 1, 0, 0, 0, 1, 0 }, 3, 3);
        ComplexEigenvalues roots = new ComplexEigenvalues(cyclic);
        Boolean cube = Has(roots, 1, 1e-12) && Has(roots, Complex.FromPolarCoordinates(1, 2 * Math.PI / 3), 1e-12) && Has(roots, Complex.FromPolarCoordinates(1, -2 * Math.PI / 3), 1e-12);

        // A triangular matrix: the diagonal.
        NDArray<Complex> triangular = NDArray<Complex>.FromArray(new Complex[] { new Complex(1, 2), 5, i, 0, new Complex(-3, 1), 7, 0, 0, 4 }, 3, 3);
        ComplexEigenvalues tri = Linalg.Eigen(triangular);
        Boolean diagonal = Has(tri, new Complex(1, 2), 1e-12) && Has(tri, new Complex(-3, 1), 1e-12) && Has(tri, 4, 1e-12);
        Console.WriteLine(cube + " " + diagonal);

        // A hermitian matrix has real eigenvalues.
        NDArray<Complex> h = new NDArray<Complex>(5, 5);
        NDArray<Complex> r = Random(5, 3);
        for (Int32 p = 0; p < 5; p++)
            for (Int32 q = 0; q < 5; q++)
                h[p, q] = (r[p, q] + Complex.Conjugate(r[q, p])) * 0.5;

        ComplexEigenvalues he = new ComplexEigenvalues(h);
        Boolean real = true;
        for (Int32 k = 0; k < 5; k++)
            real = real && Math.Abs(he.Values[k].Imaginary) < 1e-12;

        Double lengthError;
        Boolean hermitianResidual = Residual(h, he, out lengthError) < 1e-10;

        // The trace and the determinant of a matrix of 12 x 12, and the residuals of the vectors.
        NDArray<Complex> a = Random(12, 1);
        ComplexEigenvalues e = new ComplexEigenvalues(a);
        Complex sum = Complex.Zero, product = Complex.One;
        for (Int32 k = 0; k < 12; k++)
        {
            sum += e.Values[k];
            product *= e.Values[k];
        }

        Boolean trace = (sum - Linalg.Trace(a)).Magnitude < 1e-10;
        Boolean determinant = (product - Linalg.Determinant(a)).Magnitude < 1e-9 * (1 + Linalg.Determinant(a).Magnitude);
        Console.WriteLine(real + " " + hermitianResidual + " " + (trace && determinant));

        Boolean residual = Residual(a, e, out lengthError) < 1e-8;
        Console.WriteLine((residual && lengthError < 1e-12) + " " + e.Count);

        // A repeated eigenvalue (2, 2, 7): the vectors of the 2 are orthogonal to each other.
        Complex[] w = new Complex[] { new Complex(1, 1) / 3, new Complex(0, 2) / 3, new Complex(2, 0) / 3 };
        NDArray<Complex> rep = new NDArray<Complex>(3, 3);
        for (Int32 p = 0; p < 3; p++)
            for (Int32 q = 0; q < 3; q++)
                rep[p, q] = (p == q? new Complex(2, 0) : Complex.Zero) + w[p] * Complex.Conjugate(w[q]) * 9.0 * (5.0 / 9.0);

        ComplexEigenvalues re = new ComplexEigenvalues(rep);
        Int32 first = -1, second = -1;
        for (Int32 k = 0; k < 3; k++)
        {
            if ((re.Values[k] - new Complex(2, 0)).Magnitude < 1e-6)
            {
                if (first < 0)
                    first = k;
                else
                    second = k;
            }
        }

        Complex inner = Complex.Zero;
        for (Int32 p = 0; p < 3; p++)
            inner += Complex.Conjugate(re.Vector(first)[p]) * re.Vector(second)[p];

        Console.WriteLine((first >= 0 && second >= 0 && inner.Magnitude < 1e-6) + " " + (Residual(rep, re, out lengthError) < 1e-9));
    }
}
