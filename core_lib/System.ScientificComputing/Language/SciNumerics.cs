/*
 *  System.ScientificComputing.dll
 *
 *  SciNumerics (the functions of numerical analysis; they are in their own class, as a class has 511 methods at most in the metadata of an assembly): the functions of the language `sci` that take a function (a lambda `x => x ^ 2`, `(t, y) => [y[1]; -y[0]]`, or a `fn` of the block), the
 *  functions that give several results ([Q, R] = qr(A);), the special functions, and the transforms of signals.
 *
 *  A function that gives several results has a method for each count of them: [Q, R] = qr(A); calls Qr2, which gives a tuple (Scientific.cs has the list of the names: __multi).
 *  The function with one result (eig(A), sort(v), ...) is a method of Sci.
 */

import System;

using System;
using System.Numerics;
using System.ScientificComputing.LinearAlgebra;
using System.ScientificComputing.NumericalAnalysis;
using System.ScientificComputing.Signal;
using System.ScientificComputing.SpecialFunctions;

public static partial class SciNumerics
{
    ////////// The integral, the roots, the derivative, the minimum of a function of a number

    // The integral of f from a to b (adaptive); Quad2 gives the estimate of the error too.
    public static Double Quad(Func<Double, Double> f, Double a, Double b) => Integration.Quad(f, a, b).Value;

    public static (Double Value, Double Error) Quad2(Func<Double, Double> f, Double a, Double b)
    {
        QuadResult<Double> r = Integration.Quad(f, a, b);
        return (r.Value, r.Error);
    }

    // The integral by the rule of Simpson with n intervals (n is even), and by the method of Romberg.
    public static Double Simpson(Func<Double, Double> f, Double a, Double b, Double n) => Integration.Simpson(f, a, b, Sci.__Int(n));

    public static Double Romberg(Func<Double, Double> f, Double a, Double b) => Integration.Romberg(f, a, b);

    // The x between a and b where f(x) = 0 (f has not the same sign at a and b): the method of Brent, the bisection.
    public static Double FZero(Func<Double, Double> f, Double a, Double b) => Roots.Brent(f, a, b);

    public static Double Bisect(Func<Double, Double> f, Double a, Double b) => Roots.Bisect(f, a, b);

    // The root that is near x0: the method of Newton (with the derivative df, or a numerical one), the secant method (two points).
    public static Double Newton(Func<Double, Double> f, Double x0) => Roots.Newton(f, x0);

    public static Double Newton(Func<Double, Double> f, Func<Double, Double> df, Double x0) => Roots.Newton(f, df, x0);

    public static Double Secant(Func<Double, Double> f, Double x0, Double x1) => Roots.Secant(f, x0, x1);

    // The x between a and b where f is the least.
    public static Double FMin(Func<Double, Double> f, Double a, Double b) => Optimization.Brent(f, a, b);

    // The derivative and the second derivative of f at x (numerical).
    public static Double Deriv(Func<Double, Double> f, Double x) => Differentiation.Derivative(f, x);

    public static Double Deriv2(Func<Double, Double> f, Double x) => Differentiation.SecondDerivative(f, x);

    ////////// The functions of a vector

    // The gradient of f(x) (a number) at the vector x; the matrix of Jacobi of f(x) (a vector) at x.
    public static NDArray<Double> Grad(Func<Double, NDArray<Double>> f, NDArray<Double> x) => Differentiation.Gradient(f, x);

    public static NDArray<Double> Jacobian(Func<NDArray<Double>, NDArray<Double>> f, NDArray<Double> x) => Differentiation.Jacobian(f, x);

    // The vector x where f(x) is the least, from the point x0: the method of Nelder and Mead (it has not the gradient), BFGS (with the gradient g, or a numerical one).
    public static NDArray<Double> FMinSearch(Func<Double, NDArray<Double>> f, NDArray<Double> x0) => Optimization.NelderMead(f, x0).X;

    public static (NDArray<Double> X, Double Value) FMinSearch2(Func<Double, NDArray<Double>> f, NDArray<Double> x0)
    {
        OptimizeResult<Double> r = Optimization.NelderMead(f, x0);
        return (r.X, r.Value);
    }

    public static NDArray<Double> FMinUnc(Func<Double, NDArray<Double>> f, NDArray<Double> x0) => Optimization.BFGS(f, x0).X;

    public static NDArray<Double> FMinUnc(Func<Double, NDArray<Double>> f, Func<NDArray<Double>, NDArray<Double>> g, NDArray<Double> x0) => Optimization.BFGS(f, g, x0).X;

    public static (NDArray<Double> X, Double Value) FMinUnc2(Func<Double, NDArray<Double>> f, NDArray<Double> x0)
    {
        OptimizeResult<Double> r = Optimization.BFGS(f, x0);
        return (r.X, r.Value);
    }

    public static (NDArray<Double> X, Double Value) FMinUnc2(Func<Double, NDArray<Double>> f, Func<NDArray<Double>, NDArray<Double>> g, NDArray<Double> x0)
    {
        OptimizeResult<Double> r = Optimization.BFGS(f, g, x0);
        return (r.X, r.Value);
    }

    // The x where the vector of the residuals r(x) has the least length (the least squares, Levenberg and Marquardt), from x0.
    public static NDArray<Double> LsqNonlin(Func<NDArray<Double>, NDArray<Double>> r, NDArray<Double> x0) => Optimization.LevenbergMarquardt(r, x0).X;

    public static (NDArray<Double> X, Double Value) LsqNonlin2(Func<NDArray<Double>, NDArray<Double>> r, NDArray<Double> x0)
    {
        OptimizeResult<Double> result = Optimization.LevenbergMarquardt(r, x0);
        return (result.X, result.Value);
    }

    ////////// The differential equations: y' = f(t, y)

    // The values of y at the times of the steps (the rows of the matrix); Ode2 gives the times too: [t, y] = ode(f, 0, 5, [1; 0]);. y0 is a vector. OdeStiff is for a stiff equation.
    public static NDArray<Double> Ode(Func<NDArray<Double>, Double, NDArray<Double>> f, Double t0, Double t1, NDArray<Double> y0) => Ode.Solve(f, t0, t1, y0).Values;

    public static (NDArray<Double> Times, NDArray<Double> Values) Ode2(Func<NDArray<Double>, Double, NDArray<Double>> f, Double t0, Double t1, NDArray<Double> y0)
        => __Solution(Ode.Solve(f, t0, t1, y0));

    // The values at the times that are told (a vector): the rows of the matrix.
    public static NDArray<Double> Ode(Func<NDArray<Double>, Double, NDArray<Double>> f, NDArray<Double> times, NDArray<Double> y0) => Ode.SolveAt(f, times, y0).Values;

    public static (NDArray<Double> Times, NDArray<Double> Values) Ode2(Func<NDArray<Double>, Double, NDArray<Double>> f, NDArray<Double> times, NDArray<Double> y0)
        => __Solution(Ode.SolveAt(f, times, y0));

    public static NDArray<Double> OdeStiff(Func<NDArray<Double>, Double, NDArray<Double>> f, Double t0, Double t1, NDArray<Double> y0) => Ode.SolveStiff(f, t0, t1, y0).Values;

    public static (NDArray<Double> Times, NDArray<Double> Values) OdeStiff2(Func<NDArray<Double>, Double, NDArray<Double>> f, Double t0, Double t1, NDArray<Double> y0)
        => __Solution(Ode.SolveStiff(f, t0, t1, y0));

    ////////// The decompositions: several results

    // [Q, R] = qr(A);  A = Q R.
    public static (NDArray<Double> Q, NDArray<Double> R) Qr2(NDArray<Double> a)
    {
        QR<Double> d = new QR<Double>(a);
        return (d.Q, d.R);
    }

    public static (NDArray<Complex> Q, NDArray<Complex> R) Qr2(NDArray<Complex> a)
    {
        ComplexQR d = new ComplexQR(a);
        return (d.Q, d.R);
    }

    // [L, U, P] = lu(A);  P A = L U (L has 1 on its diagonal, P is a matrix of 0 and 1).
    public static (NDArray<Double> L, NDArray<Double> U, NDArray<Double> P) Lu3(NDArray<Double> a)
    {
        LU<Double> d = new LU<Double>(a);
        NDArray<Double> f = d.Factors;
        Int32[] perm = d.Permutation;
        Int32 n = d.Size;

        NDArray<Double> l = new NDArray<Double>(n, n);
        NDArray<Double> u = new NDArray<Double>(n, n);
        NDArray<Double> p = new NDArray<Double>(n, n);

        for (Int32 i = 0; i < n; i++)
        {
            for (Int32 j = 0; j < n; j++)
            {
                if (j < i)
                    l[i, j] = f[i, j];
                else
                    u[i, j] = f[i, j];
            }

            l[i, i] = 1.0;
            p[i, perm[i]] = 1.0;
        }

        return (l, u, p);
    }

    // [V, D] = eig(A);  A V = V D: the columns of V are the eigenvectors, D has the eigenvalues on its diagonal (complex). eigsym is for a symmetric matrix (real).
    public static (NDArray<Complex> V, NDArray<Complex> D) Eig2(NDArray<Complex> a)
    {
        ComplexEigenvalues e = new ComplexEigenvalues(a);
        return (e.Vectors, Sci.Diag(e.Values));
    }

    public static (NDArray<Complex> V, NDArray<Complex> D) Eig2(NDArray<Double> a) => Eig2(Sci.__C(a));

    public static (NDArray<Double> V, NDArray<Double> D) EigSym2(NDArray<Double> a)
    {
        SymmetricEigen<Double> e = new SymmetricEigen<Double>(a);
        return (e.Vectors, Sci.Diag(e.Values));
    }

    // [U, S, V] = svd(A);  A = U S V': S has the singular values on its diagonal (the greatest first).
    public static (NDArray<Double> U, NDArray<Double> S, NDArray<Double> V) Svd3(NDArray<Double> a)
    {
        SVD<Double> d = new SVD<Double>(a);
        return (d.U, Sci.Diag(d.Values), d.V);
    }

    public static (NDArray<Complex> U, NDArray<Double> S, NDArray<Complex> V) Svd3(NDArray<Complex> a)
    {
        ComplexSVD d = new ComplexSVD(a);
        return (d.U, Sci.Diag(d.Values), d.V);
    }

    // [s, k] = sort(v);  the items in ascending order, and their indexes in v.   [m, k] = max(v);  the greatest and its index (min is the same).
    public static (NDArray<Double> Values, NDArray<Double> Indexes) Sort2(NDArray<Double> a)
    {
        Double[] items = a.ToArray();
        Int32[] order = new Int32[items.Length];
        for (Int32 k = 0; k < order.Length; k++)
            order[k] = k;

        // A stable insertion sort of the indexes (the order of equal items is kept).
        for (Int32 i = 1; i < order.Length; i++)
        {
            Int32 v = order[i];
            Int32 j = i - 1;

            while (j >= 0 && items[order[j]] > items[v])
            {
                order[j + 1] = order[j];
                j--;
            }

            order[j + 1] = v;
        }

        Double[] sorted = new Double[items.Length];
        Double[] indexes = new Double[items.Length];

        for (Int32 k = 0; k < order.Length; k++)
        {
            sorted[k] = items[order[k]];
            indexes[k] = order[k];
        }

        return (NDArray<Double>.FromArray(sorted, sorted.Length), NDArray<Double>.FromArray(indexes, indexes.Length));
    }

    public static (Double Value, Double Index) Max2(NDArray<Double> a)
    {
        Double index = Sci.__Arg(a, false);
        return (a.ToArray()[Sci.__Int(index)], index);
    }

    public static (Double Value, Double Index) Min2(NDArray<Double> a)
    {
        Double index = Sci.__Arg(a, true);
        return (a.ToArray()[Sci.__Int(index)], index);
    }

    // [X, Y] = meshgrid(x, y);  the matrices of the points of a grid: X has the vector x in each row, Y has y in each column.
    public static (NDArray<Double> X, NDArray<Double> Y) MeshGrid2(NDArray<Double> x, NDArray<Double> y)
    {
        Int32 rows = y.Length;
        Int32 columns = x.Length;
        Double[] xs = x.ToArray();
        Double[] ys = y.ToArray();
        NDArray<Double> gx = new NDArray<Double>(rows, columns);
        NDArray<Double> gy = new NDArray<Double>(rows, columns);

        for (Int32 i = 0; i < rows; i++)
        {
            for (Int32 j = 0; j < columns; j++)
            {
                gx[i, j] = xs[j];
                gy[i, j] = ys[i];
            }
        }

        return (gx, gy);
    }

    ////////// The special functions (for a number, and for each item of an array)

    public static Double Gamma(Double x) => Special.Gamma(x);
    public static NDArray<Double> Gamma(NDArray<Double> a) => __Each(0, a);

    public static Double GammaLn(Double x) => Special.LogGamma(x);
    public static NDArray<Double> GammaLn(NDArray<Double> a) => __Each(1, a);

    public static Double Digamma(Double x) => Special.Digamma(x);
    public static NDArray<Double> Digamma(NDArray<Double> a) => __Each(2, a);

    public static Double Erf(Double x) => Special.Erf(x);
    public static NDArray<Double> Erf(NDArray<Double> a) => __Each(3, a);

    public static Double Erfc(Double x) => Special.Erfc(x);
    public static NDArray<Double> Erfc(NDArray<Double> a) => __Each(4, a);

    public static Double ErfInv(Double y) => Special.ErfInv(y);
    public static NDArray<Double> ErfInv(NDArray<Double> a) => __Each(5, a);

    public static Double Expm1(Double x) => Special.Expm1(x);
    public static NDArray<Double> Expm1(NDArray<Double> a) => __Each(6, a);

    // n! and the binomial coefficient (n is the number of items, k of them are taken).
    public static Double Factorial(Double n) => Special.Factorial(Sci.__Int(n));

    public static Double Nchoosek(Double n, Double k) => Special.Binomial(Sci.__Int(n), Sci.__Int(k));

    public static Double Beta(Double a, Double b) => Special.Beta(a, b);

    // The regularized incomplete gamma function P(a, x), and beta function I(x; a, b).
    public static Double GammaInc(Double a, Double x) => Special.GammaP(a, x);

    public static Double BetaInc(Double x, Double a, Double b) => Special.BetaI(a, b, x);

    // The functions of Bessel of the integer order n: of the first kind J and the second kind Y, the modified I and K.
    public static Double BesselJ(Double n, Double x) => Bessel.J(Sci.__Int(n), x);
    public static NDArray<Double> BesselJ(Double n, NDArray<Double> a) => __Bessel('J', n, a);

    public static Double BesselY(Double n, Double x) => Bessel.Y(Sci.__Int(n), x);
    public static NDArray<Double> BesselY(Double n, NDArray<Double> a) => __Bessel('Y', n, a);

    public static Double BesselI(Double n, Double x) => Bessel.I(Sci.__Int(n), x);
    public static NDArray<Double> BesselI(Double n, NDArray<Double> a) => __Bessel('I', n, a);

    public static Double BesselK(Double n, Double x) => Bessel.K(Sci.__Int(n), x);
    public static NDArray<Double> BesselK(Double n, NDArray<Double> a) => __Bessel('K', n, a);

    ////////// The signals

    // The transform of Fourier of a matrix (the two dimensions), and its inverse.
    public static NDArray<Complex> Fft2(NDArray<Complex> a) => Fft.Forward2D(a);
    public static NDArray<Complex> Fft2(NDArray<Double> a) => Fft.Forward2D(Sci.__C(a));

    public static NDArray<Complex> IFft2(NDArray<Complex> a) => Fft.Inverse2D(a);
    public static NDArray<Complex> IFft2(NDArray<Double> a) => Fft.Inverse2D(Sci.__C(a));

    // The convolution of two vectors (the length is the sum of their lengths - 1).
    public static NDArray<Double> Conv(NDArray<Double> a, NDArray<Double> b) => Fft.Convolve(a, b);

    // The frequencies of the transform of n samples that are at the distance d: fftfreq(8, 0.1).
    public static NDArray<Double> FftFreq(Double n, Double d) => Fft.Frequencies(Sci.__Int(n), d);

    // The cosine transform, and its inverse.
    public static NDArray<Double> Dct(NDArray<Double> a) => Dct.Forward(a);

    public static NDArray<Double> IDct(NDArray<Double> a) => Dct.Inverse(a);

    // The windows of n points: hann(n), hamming(n), blackman(n).
    public static NDArray<Double> Hann(Double n) => Window.Hann<Double>(Sci.__Int(n));

    public static NDArray<Double> Hamming(Double n) => Window.Hamming<Double>(Sci.__Int(n));

    public static NDArray<Double> Blackman(Double n) => Window.Blackman<Double>(Sci.__Int(n));

    ////////// What the methods use

    // The result of the solution of an equation: the times (a vector) and the values (a row for each time).
    private static (NDArray<Double> Times, NDArray<Double> Values) __Solution(OdeSolution<Double> s)
    {
        Double[] times = s.Times;
        return (NDArray<Double>.FromArray(times, times.Length), s.Values);
    }

    // The function of Bessel of an order for each item of an array (a lambda that has the order is a closure, and the loop is simpler).
    private static NDArray<Double> __Bessel(Char kind, Double n, NDArray<Double> a)
    {
        Double[] items = a.ToArray();
        Int32 order = Sci.__Int(n);

        for (Int32 k = 0; k < items.Length; k++)
        {
            switch (kind)
            {
                case 'J':
                    items[k] = Bessel.J(order, items[k]);
                    break;

                case 'Y':
                    items[k] = Bessel.Y(order, items[k]);
                    break;

                case 'I':
                    items[k] = Bessel.I(order, items[k]);
                    break;

                default:
                    items[k] = Bessel.K(order, items[k]);
                    break;
            }
        }

        return NDArray<Double>.FromArray(items, a.Shape);
    }

    // A special function for each item of an array: the number tells which (a lambda would do, but this is simpler for the compiler).
    private static NDArray<Double> __Each(Int32 op, NDArray<Double> a)
    {
        Double[] items = a.ToArray();

        for (Int32 k = 0; k < items.Length; k++)
        {
            switch (op)
            {
                case 0:
                    items[k] = Special.Gamma(items[k]);
                    break;

                case 1:
                    items[k] = Special.LogGamma(items[k]);
                    break;

                case 2:
                    items[k] = Special.Digamma(items[k]);
                    break;

                case 3:
                    items[k] = Special.Erf(items[k]);
                    break;

                case 4:
                    items[k] = Special.Erfc(items[k]);
                    break;

                case 5:
                    items[k] = Special.ErfInv(items[k]);
                    break;

                default:
                    items[k] = Special.Expm1(items[k]);
                    break;
            }
        }

        return NDArray<Double>.FromArray(items, a.Shape);
    }
}
