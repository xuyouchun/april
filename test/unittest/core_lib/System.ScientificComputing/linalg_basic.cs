// LinearAlgebra: the dot product, the product of matrices (the threads share the big ones), the LU decomposition: Solve, Determinant, Inverse.

/* EXPECT

32 True
[[19, 22],
[43, 50]] [17, 39] [67, 78]
True True True
-2 True True
True True
True True
True
caught

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.LinearAlgebra;

class Program
{
    static Double Next(ref Int64 seed)
    {
        seed = (seed * 6364136223846793005 + 1442695040888963407);
        return (Double)((seed >> 33) & 1048575) / 1048576.0 - 0.5;
    }

    static NDArray<Double> Random(Int32 m, Int32 n, Int64 seed)
    {
        NDArray<Double> a = new NDArray<Double>(m, n);
        for (Int32 i = 0; i < m; i++)
            for (Int32 j = 0; j < n; j++)
                a[i, j] = Next(ref seed);

        return a;
    }

    // The product by the definition: the sums in the order of the formula.
    static NDArray<Double> Naive(NDArray<Double> a, NDArray<Double> b)
    {
        NDArray<Double> c = new NDArray<Double>(a.Rows, b.Columns);
        for (Int32 i = 0; i < a.Rows; i++)
            for (Int32 j = 0; j < b.Columns; j++)
            {
                Double s = 0;
                for (Int32 k = 0; k < a.Columns; k++)
                    s += a[i, k] * b[k, j];

                c[i, j] = s;
            }

        return c;
    }

    static Double MaxDifference(NDArray<Double> a, NDArray<Double> b)
    {
        Double worst = 0;
        for (Int32 i = 0; i < a.Rows; i++)
            for (Int32 j = 0; j < a.Columns; j++)
            {
                Double d = a[i, j] - b[i, j];
                worst = Math.Max(worst, d < 0? -d : d);
            }

        return worst;
    }

    [EntryPoint]
    public static void Main()
    {
        NDArray<Int32> x = NDArray<Int32>.FromArray(new Int32[] { 1, 2, 3, 4 }, 4);
        NDArray<Int32> y = NDArray<Int32>.FromArray(new Int32[] { 1, 2, 3, 4 }, 4);
        Console.WriteLine(Linalg.Dot(x, y) + 2 + " " + (Linalg.Dot(x, y) == 30));

        NDArray<Int32> a = NDArray<Int32>.FromArray(new Int32[] { 1, 2, 3, 4 }, 2, 2);
        NDArray<Int32> b = NDArray<Int32>.FromArray(new Int32[] { 5, 6, 7, 8 }, 2, 2);
        Console.WriteLine(Linalg.MatMul(a, b) + " " + Linalg.MatMul(a, NDArray<Int32>.FromArray(new Int32[] { 5, 6 }, 2)) + " "
                + Linalg.MatMul(NDArray<Int32>.FromArray(new Int32[] { 5, 6 }, 2), b));

        // The product of matrices that are not square, and of a view (the transposed one).
        NDArray<Double> p = Random(7, 5, 1), q = Random(5, 9, 2);
        Boolean ok1 = MaxDifference(Linalg.MatMul(p, q), Naive(p, q)) < 1e-12;
        NDArray<Double> pt = Random(5, 7, 3).Transpose();
        Boolean ok2 = MaxDifference(Linalg.MatMul(pt, q), Naive(pt, q)) < 1e-12;

        // A big one: the rows are shared by the threads.
        NDArray<Double> big1 = Random(150, 120, 4), big2 = Random(120, 130, 5);
        Boolean ok3 = MaxDifference(Linalg.MatMul(big1, big2), Naive(big1, big2)) < 1e-11;
        Console.WriteLine(ok1 + " " + ok2 + " " + ok3);

        // A system: 2 x + y = 3, x + 3 y = 5, the determinant is 5.
        NDArray<Double> m = NDArray<Double>.FromArray(new Double[] { 2, 1, 1, 3 }, 2, 2);
        NDArray<Double> rhs = NDArray<Double>.FromArray(new Double[] { 3, 5 }, 2);
        NDArray<Double> solution = Linalg.Solve(m, rhs);
        Console.WriteLine((Linalg.Determinant(NDArray<Double>.FromArray(new Double[] { 1, 2, 3, 4 }, 2, 2)) + 0.0) + " "
                + (Math.Abs(solution[0] - 0.8) < 1e-12 && Math.Abs(solution[1] - 1.4) < 1e-12) + " "
                + (Math.Abs(Linalg.Determinant(m) - 5) < 1e-12));

        // A matrix of 40 x 40: the inverse and the solution have a small error.
        NDArray<Double> r = Random(40, 40, 6);
        NDArray<Double> inverse = Linalg.Inverse(r);
        NDArray<Double> product = Linalg.MatMul(r, inverse);
        Boolean inverseOk = MaxDifference(product, NDArray<Double>.Identity(40)) < 1e-9;

        NDArray<Double> rhs2 = Random(40, 3, 7);
        NDArray<Double> sol = Linalg.Solve(r, rhs2);
        Boolean solveOk = MaxDifference(Linalg.MatMul(r, sol), rhs2) < 1e-10;
        Console.WriteLine(inverseOk + " " + solveOk);

        // Single: the same code.
        NDArray<Single> fs = NDArray<Single>.FromArray(new Single[] { 4, 3, 6, 3 }, 2, 2);
        NDArray<Single> fsol = Linalg.Solve(fs, NDArray<Single>.FromArray(new Single[] { 10, 12 }, 2));
        Console.WriteLine((Math.Abs((Double)fsol[0] - 1) < 1e-5) + " " + (Math.Abs((Double)fsol[1] - 2) < 1e-5));

        // The trace and the outer product.
        NDArray<Int32> outer = Linalg.Outer(NDArray<Int32>.FromArray(new Int32[] { 1, 2 }, 2), NDArray<Int32>.FromArray(new Int32[] { 3, 4 }, 2));
        Console.WriteLine(Linalg.Trace(outer) == 11);

        // A singular matrix.
        LU<Double> lu = new LU<Double>(NDArray<Double>.FromArray(new Double[] { 1, 2, 2, 4 }, 2, 2));
        try
        {
            lu.Solve(rhs);
            Console.WriteLine("not caught");
        }
        catch (InvalidOperationException)
        {
            Console.WriteLine("caught");
        }
    }
}
