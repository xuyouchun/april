// The functions of BLAS and LAPACK (OpenBLAS, when it is there) and the loops of the library give the same results: the product of matrices of Double and
// of Single, the dot product of long vectors, the solution of a system. (Without the library of C the two are the same code: the test passes too.)

/* EXPECT

matmul True True
rectangular True
dot True
solve True True
switch True

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.LinearAlgebra;

class Program
{
    static NDArray<Double> Make(Int32 rows, Int32 columns, Double seed)
    {
        NDArray<Double> a = new NDArray<Double>(rows, columns);
        for (Int32 i = 0; i < rows; i++)
            for (Int32 j = 0; j < columns; j++)
                a[i, j] = Math.Sin(seed + i * 0.37 + j * 0.91) + (i == j? 3.0 : 0.0);

        return a;
    }

    static Double MaxDifference(NDArray<Double> a, NDArray<Double> b)
    {
        Double worst = 0;
        Double[] x = a.ToArray(), y = b.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
            worst = Math.Max(worst, Math.Abs(x[k] - y[k]) / (1 + Math.Abs(y[k])));

        return worst;
    }

    [EntryPoint]
    public static void Main()
    {
        // The product, Double and Single, big enough to be given to the library of C.
        NDArray<Double> a = Make(120, 120, 1), b = Make(120, 120, 2);

        NativeBlas.Enabled = false;
        NDArray<Double> managed = Linalg.MatMul(a, b);
        NativeBlas.Enabled = true;
        NDArray<Double> native = Linalg.MatMul(a, b);

        NDArray<Single> sa = new NDArray<Single>(100, 100), sb = new NDArray<Single>(100, 100);
        for (Int32 i = 0; i < 100; i++)
            for (Int32 j = 0; j < 100; j++)
            {
                sa[i, j] = (Single)Math.Sin(i * 0.3 + j);
                sb[i, j] = (Single)Math.Cos(i + j * 0.2);
            }

        NativeBlas.Enabled = false;
        NDArray<Single> sManaged = Linalg.MatMul(sa, sb);
        NativeBlas.Enabled = true;
        NDArray<Single> sNative = Linalg.MatMul(sa, sb);

        Double sWorst = 0;
        Single[] u = sManaged.ToArray(), v = sNative.ToArray();
        for (Int32 k = 0; k < u.Length; k++)
            sWorst = Math.Max(sWorst, Math.Abs(u[k] - v[k]) / (1 + Math.Abs(v[k])));

        Console.WriteLine("matmul " + (MaxDifference(native, managed) < 1e-11) + " " + (sWorst < 1e-3));

        // Matrices that are not square, and a slice that is not at the start of the array.
        NDArray<Double> r = Make(70, 200, 3), s = Make(200, 40, 4);
        NativeBlas.Enabled = false;
        NDArray<Double> rManaged = Linalg.MatMul(r, s);
        NativeBlas.Enabled = true;
        NDArray<Double> rNative = Linalg.MatMul(r, s);
        Console.WriteLine("rectangular " + (MaxDifference(rNative, rManaged) < 1e-11));

        // The dot product.
        NDArray<Double> x = new NDArray<Double>(20000), y = new NDArray<Double>(20000);
        for (Int32 k = 0; k < 20000; k++)
        {
            x[k] = Math.Sin(k * 0.01);
            y[k] = Math.Cos(k * 0.013);
        }

        NativeBlas.Enabled = false;
        Double dManaged = Linalg.Dot(x, y);
        NativeBlas.Enabled = true;
        Double dNative = Linalg.Dot(x, y);
        Console.WriteLine("dot " + (Math.Abs(dManaged - dNative) < 1e-9 * (1 + Math.Abs(dManaged))));

        // A system of equations: A x = b, with a vector and with matrix of the right sides; the residual is small.
        NDArray<Double> m = Make(80, 80, 5), rhs = Make(80, 1, 6).Reshape(80), rhsMatrix = Make(80, 3, 7);
        NDArray<Double> solution = Linalg.Solve(m, rhs), solutions = Linalg.Solve(m, rhsMatrix);
        Double residual = MaxDifference(Linalg.MatMul(m, solution), rhs);
        Double residuals = MaxDifference(Linalg.MatMul(m, solutions), rhsMatrix);
        Console.WriteLine("solve " + (residual < 1e-9) + " " + (residuals < 1e-9));

        // Enabled = false and true again: the same values.
        NativeBlas.Enabled = false;
        NDArray<Double> off = Linalg.MatMul(a, b);
        NativeBlas.Enabled = true;
        NDArray<Double> on = Linalg.MatMul(a, b);
        Console.WriteLine("switch " + (MaxDifference(off, managed) == 0 && MaxDifference(on, native) == 0));
    }
}
