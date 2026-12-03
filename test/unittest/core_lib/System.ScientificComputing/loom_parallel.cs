// The loops of the library that are parallel loops of Loom (<%lm for ... par %>): the product of matrices, the elementwise operations of the
// arrays, the product of a sparse matrix with a vector, the transform of the rows and of the columns of a 2D transform. The sizes are over the
// ones that make them parallel, and the results are those of the plain loops.

/* EXPECT

elementwise Double True
elementwise Complex True
product True
sparse True
fft2d Double True
fft2d Complex True
inverse True

*/

import System;
import System.ScientificComputing;

using System;
using System.Numerics;
using System.ScientificComputing;
using System.ScientificComputing.LinearAlgebra;
using System.ScientificComputing.Signal;
using System.ScientificComputing.Sparse;
using System.ScientificComputing.Statistics;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Xoshiro256 g = new Xoshiro256(11);

        // The elementwise operations: the same operation for each item, whatever the parts are.
        Int32 n = 300000;
        NDArray<Double> x = g.Uniform(n), y = g.Uniform(n);
        NDArray<Double> sum = x + y, diff = x - y, prod = x * y, quot = x / (y + 1.0);
        NDArray<Double> scaled = x * 3.0, shifted = 2.0 - x, ratio = 1.0 / (y + 1.0);

        Boolean ok = true;
        for (Int32 k = 0; k < n; k++)
        {
            ok = ok && sum[k] == x[k] + y[k] && diff[k] == x[k] - y[k] && prod[k] == x[k] * y[k] && quot[k] == x[k] / (y[k] + 1.0);
            ok = ok && scaled[k] == x[k] * 3.0 && shifted[k] == 2.0 - x[k] && ratio[k] == 1.0 / (y[k] + 1.0);
        }

        Console.WriteLine("elementwise Double " + ok);

        // The same with a type that has no fast path (the operators of the generic math).
        Int32 m = 140000;
        NDArray<Complex> c = new NDArray<Complex>(m), d = new NDArray<Complex>(m);
        for (Int32 k = 0; k < m; k++)
        {
            c[k] = new Complex(x[k], y[k]);
            d[k] = new Complex(y[k], 1.0 + x[k]);
        }

        NDArray<Complex> cp = c * d, cs = c - d;
        Boolean complexOk = true;
        for (Int32 k = 0; k < m; k++)
            complexOk = complexOk && cp[k] == c[k] * d[k] && cs[k] == c[k] - d[k];

        Console.WriteLine("elementwise Complex " + complexOk);

        // The product of matrices: a block of rows for each part.
        Int32 size = 130;
        NDArray<Double> a = g.Uniform(size, size + 7), b = g.Uniform(size + 7, size + 3);
        NDArray<Double> ab = Linalg.MatMul(a, b);
        Double worst = 0;
        for (Int32 i = 0; i < size; i++)
        {
            for (Int32 j = 0; j < size + 3; j++)
            {
                Double s = 0;
                for (Int32 k = 0; k < size + 7; k++)
                    s = s + a[i, k] * b[k, j];

                worst = Math.Max(worst, Math.Abs(s - ab[i, j]));
            }
        }

        Console.WriteLine("product " + (worst < 1e-12));

        // The product of a sparse matrix (a tridiagonal one, 3 items for each row) with a vector.
        Int32 rows = 60000;
        Int32[] ri = new Int32[3 * rows - 2], ci = new Int32[3 * rows - 2];
        Double[] values = new Double[3 * rows - 2];
        Int32 count = 0;
        for (Int32 i = 0; i < rows; i++)
        {
            if (i > 0)
            {
                ri[count] = i; ci[count] = i - 1; values[count] = -1.0;
                count++;
            }

            ri[count] = i; ci[count] = i; values[count] = 2.0;
            count++;

            if (i < rows - 1)
            {
                ri[count] = i; ci[count] = i + 1; values[count] = -1.0;
                count++;
            }
        }

        SparseMatrix<Double> laplacian = SparseMatrix<Double>.FromTriplets(rows, rows, ri, ci, values);
        NDArray<Double> v = g.Uniform(rows);
        NDArray<Double> lv = laplacian.MatVec(v);

        Boolean sparseOk = true;
        for (Int32 i = 0; i < rows; i++)
        {
            Double s = 0;
            if (i > 0)
                s = s + -1.0 * v[i - 1];

            s = s + 2.0 * v[i];
            if (i < rows - 1)
                s = s + -1.0 * v[i + 1];

            sparseOk = sparseOk && Math.Abs(s - lv[i]) < 1e-12;
        }

        Console.WriteLine("sparse " + sparseOk);

        // The 2D transform: the rows, then the columns, one transform for each; the plain loops give the same numbers.
        Int32 side = 128;
        NDArray<Double> re = g.Uniform(side, side), im = g.Uniform(side, side);
        Spectrum<Double> spectrum = Fft.Forward2D(re, im);

        Double[] mr = new Double[side * side], mi = new Double[side * side];
        for (Int32 i = 0; i < side; i++)
            for (Int32 j = 0; j < side; j++)
            {
                mr[i * side + j] = re[i, j];
                mi[i * side + j] = im[i, j];
            }

        Double[] tr = new Double[side], ti = new Double[side];
        for (Int32 i = 0; i < side; i++)
        {
            for (Int32 j = 0; j < side; j++)
            {
                tr[j] = mr[i * side + j];
                ti[j] = mi[i * side + j];
            }

            Fft.Transform(tr, ti, false);
            for (Int32 j = 0; j < side; j++)
            {
                mr[i * side + j] = tr[j];
                mi[i * side + j] = ti[j];
            }
        }

        for (Int32 j = 0; j < side; j++)
        {
            for (Int32 i = 0; i < side; i++)
            {
                tr[i] = mr[i * side + j];
                ti[i] = mi[i * side + j];
            }

            Fft.Transform(tr, ti, false);
            for (Int32 i = 0; i < side; i++)
            {
                mr[i * side + j] = tr[i];
                mi[i * side + j] = ti[i];
            }
        }

        Boolean fftOk = true;
        for (Int32 i = 0; i < side; i++)
            for (Int32 j = 0; j < side; j++)
                fftOk = fftOk && spectrum.Real[i, j] == mr[i * side + j] && spectrum.Imaginary[i, j] == mi[i * side + j];

        Console.WriteLine("fft2d Double " + fftOk);

        // The matrix of Complex numbers: the same transform.
        NDArray<Complex> field = new NDArray<Complex>(side, side);
        for (Int32 i = 0; i < side; i++)
            for (Int32 j = 0; j < side; j++)
                field[i, j] = new Complex(re[i, j], im[i, j]);

        NDArray<Complex> transformed = Fft.Forward2D(field);
        Boolean complexFft = true;
        for (Int32 i = 0; i < side; i++)
            for (Int32 j = 0; j < side; j++)
                complexFft = complexFft && transformed[i, j].Real == mr[i * side + j] && transformed[i, j].Imaginary == mi[i * side + j];

        Console.WriteLine("fft2d Complex " + complexFft);

        // The inverse gives the matrix back.
        Spectrum<Double> back = Fft.Inverse2D(spectrum.Real, spectrum.Imaginary);
        Double error = 0;
        for (Int32 i = 0; i < side; i++)
            for (Int32 j = 0; j < side; j++)
                error = Math.Max(error, Math.Max(Math.Abs(back.Real[i, j] - re[i, j]), Math.Abs(back.Imaginary[i, j] - im[i, j])));

        Console.WriteLine("inverse " + (error < 1e-12));
    }
}
