// Automatic differentiation (Dual), sparse matrices (CSR, conjugate gradient, BiCGStab), Bessel functions.

/* EXPECT

True True True
True
True True
True True True True
16 2 -1 0 6x6
[1, 0, 0, 0, 0, 1]
0 4 1
5 2 2
16 [0, 0, 0, 0, 0, 7]
True True True True
True True True True
True True True True True
True True True
True True True
True True True

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.AutoDiff;
using System.ScientificComputing.Sparse;
using System.ScientificComputing.SpecialFunctions;

class Program
{
    static Boolean Near(Double a, Double b, Double tolerance)
    {
        return Math.Abs(a - b) <= tolerance * Math.Max(1.0, Math.Abs(b));
    }

    static Dual<Double> Poly(Dual<Double> x)
    {
        return DualMath.Sin(x) * DualMath.Exp(x) + x * x * x / 3.0;
    }

    static Dual<Double> Norm2(Dual<Double>[] v)
    {
        Dual<Double> sum = new Dual<Double>(0.0);
        for (Int32 k = 0; k < v.Length; k++)
            sum = sum + v[k] * v[k];

        return DualMath.Sqrt(sum);
    }

    static Dual<Double>[] Polar(Dual<Double>[] v)
    {
        return new Dual<Double>[] { v[0] * DualMath.Cos(v[1]), v[0] * DualMath.Sin(v[1]) };
    }

    static SparseMatrix<Double> Laplacian(Int32 n)
    {
        Int32[] r = new Int32[3 * n], c = new Int32[3 * n];
        Double[] v = new Double[3 * n];
        Int32 m = 0;

        for (Int32 i = 0; i < n; i++)
        {
            r[m] = i; c[m] = i; v[m] = 2; m++;
            if (i > 0) { r[m] = i; c[m] = i - 1; v[m] = -1; m++; }
            if (i < n - 1) { r[m] = i; c[m] = i + 1; v[m] = -1; m++; }
        }

        Int32[] rr = new Int32[m], cc = new Int32[m];
        Double[] vv = new Double[m];
        for (Int32 k = 0; k < m; k++) { rr[k] = r[k]; cc[k] = c[k]; vv[k] = v[k]; }

        return SparseMatrix<Double>.FromTriplets(n, n, rr, cc, vv);
    }

    [EntryPoint]
    public static void Main()
    {
        // The derivative: f = sin(x) exp(x) + x^3 / 3, f' = exp(x) (sin x + cos x) + x^2.
        Double x0 = 0.7;
        Double exact = Math.Exp(x0) * (Math.Sin(x0) + Math.Cos(x0)) + x0 * x0;
        Dual<Double> d = AutoDiff.Evaluate<Double>(Poly, x0);
        Console.WriteLine(Near(d.Value, Math.Sin(x0) * Math.Exp(x0) + x0 * x0 * x0 / 3, 1e-14) + " " + Near(d.Derivative, exact, 1e-14) + " "
            + Near(AutoDiff.Derivative<Double>(Poly, x0), exact, 1e-14));

        // The second derivative: exp(x) (2 cos x) + 2 x.
        Console.WriteLine(Near(AutoDiff.SecondDerivative<Double>(Poly, x0), Math.Exp(x0) * 2 * Math.Cos(x0) + 2 * x0, 1e-6));

        // The gradient of the norm of (3, 4) is (0.6, 0.8); the Jacobian of the polar coordinates.
        NDArray<Double> point = NDArray<Double>.FromArray(new Double[] { 3, 4 }, 2);
        NDArray<Double> g = AutoDiff.Gradient<Double>(Norm2, point);
        Console.WriteLine(Near(g[0], 0.6, 1e-14) + " " + Near(g[1], 0.8, 1e-14));

        NDArray<Double> pr = NDArray<Double>.FromArray(new Double[] { 2, 0.5 }, 2);
        NDArray<Double> jac = AutoDiff.Jacobian<Double>(Polar, pr);
        Console.WriteLine(Near(jac[0, 0], Math.Cos(0.5), 1e-14) + " " + Near(jac[0, 1], -2 * Math.Sin(0.5), 1e-14) + " " + Near(jac[1, 0], Math.Sin(0.5), 1e-14)
            + " " + Near(jac[1, 1], 2 * Math.Cos(0.5), 1e-14));

        // The sparse matrices.
        SparseMatrix<Double> a = Laplacian(6);
        Console.WriteLine(a.Count + " " + a[2, 2] + " " + a[2, 3] + " " + a[0, 5] + " " + a.Rows + "x" + a.Columns);

        NDArray<Double> ones = NDArray<Double>.FromArray(new Double[] { 1, 1, 1, 1, 1, 1 }, 6);
        Console.WriteLine(a.MatVec(ones));

        SparseMatrix<Double> at = a.Transpose();
        Console.WriteLine((a - at).Count + " " + (a + a).ToDense()[1, 1] + " " + (a * 0.5)[3, 3]);

        // The triplets of the same place are added.
        SparseMatrix<Double> t = SparseMatrix<Double>.FromTriplets(2, 2, new Int32[] { 0, 1, 0 }, new Int32[] { 1, 0, 1 }, new Double[] { 1, 2, 4 });
        Console.WriteLine(t[0, 1] + " " + t[1, 0] + " " + t.Count);
        Console.WriteLine(SparseMatrix<Double>.FromDense(a.ToDense()).Count + " " + a.MatMul(NDArray<Double>.FromArray(new Double[] { 1, 2, 3, 4, 5, 6 }, 6, 1)).Reshape(6));

        // The solvers on a large system: -u'' = 1 (the exact solution is quadratic).
        Int32 n = 400;
        SparseMatrix<Double> big = Laplacian(n);
        NDArray<Double> rhs = NDArray<Double>.FromArray(new Double[n], n);
        for (Int32 k = 0; k < n; k++)
            rhs[k] = 1;

        SolveResult<Double> cg = big.ConjugateGradient(rhs, 1e-12, 2000);
        SolveResult<Double> bi = big.BiCgStab(rhs, 1e-12, 2000);
        Console.WriteLine(cg.Converged + " " + bi.Converged + " " + Near(cg.X[n / 2 - 1], 0.5 * (n / 2) * (n + 1 - n / 2), 1e-8) + " " + Near(bi.X[n / 2 - 1], cg.X[n / 2 - 1], 1e-8));

        // Not symmetric: BiCGStab.
        Double[] nv = new Double[] { 4, 1, 0, 2, 5, 1, 0, 3, 6 };
        SparseMatrix<Double> ns = SparseMatrix<Double>.FromDense(NDArray<Double>.FromArray(nv, 3, 3));
        SolveResult<Double> r = ns.BiCgStab(NDArray<Double>.FromArray(new Double[] { 1, 2, 3 }, 3));
        NDArray<Double> back = ns.MatVec(r.X);
        Console.WriteLine(r.Converged + " " + Near(back[0], 1, 1e-10) + " " + Near(back[1], 2, 1e-10) + " " + Near(back[2], 3, 1e-10));

        // The Bessel functions.
        Console.WriteLine(Near(Bessel.J(0, 1), 0.7651976865579666, 1e-14) + " " + Near(Bessel.J(1, 2), 0.5767248077568734, 1e-14) + " " + Near(Bessel.J(2, 5), 0.04656511627775222, 1e-14)
            + " " + Near(Bessel.J(0, 50), 0.05581232766925181, 1e-13) + " " + Near(Bessel.J(3, -2), -Bessel.J(3, 2), 1e-15));
        Console.WriteLine(Near(Bessel.Y(0, 1), 0.08825696421567697, 1e-12) + " " + Near(Bessel.Y(1, 2), -0.10703243154093754, 1e-12) + " " + Near(Bessel.Y(2, 0.5), -5.441370837, 1e-8));
        Console.WriteLine(Near(Bessel.I(0, 1), 1.2660658777520082, 1e-14) + " " + Near(Bessel.I(1, 2), 1.5906368546373291, 1e-14) + " " + Near(Bessel.I(0, 30), 781672297823.9773, 1e-6));
        Console.WriteLine(Near(Bessel.K(0, 1), 0.42102443824070834, 1e-13) + " " + Near(Bessel.K(1, 2), 0.13986588181652243, 1e-13) + " " + Near(Bessel.K(2, 0.1), 199.50396, 1e-6));
    }
}
