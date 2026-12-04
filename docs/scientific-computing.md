# System.ScientificComputing

A library of its own (`core_lib/System.ScientificComputing/`, the assembly `System.ScientificComputing.apl`): arrays of many dimensions, small vectors and matrices
whose sizes are in the types, linear algebra. It is not in `System.apl`; a program uses it with:

```cs
import System.ScientificComputing;

using System.ScientificComputing;
using System.ScientificComputing.LinearAlgebra;
```

Build it with `april build core_lib/System.ScientificComputing/ScientificComputing.solution -o <folder>` (the assembly is named by the project), and give the
`.apl` to the program: `april run prog.cs <folder>/System.ScientificComputing.apl`. The tests (`test/unittest/core_lib/System.ScientificComputing/`, `test_scientific.py`) do it.

The root namespace is the name of the assembly: `System.ScientificComputing` has `NDArray<T>`, `Vec<T, N>`, `Mat<T, R, C>`; `.LinearAlgebra` has `Linalg` and `LU<T>`.

## `NDArray<T>`: an array of any number of dimensions

`T` is a number (`where T : INumberBase<T>`: the integers, `Single`, `Double`). The items are in the memory of an array of the language, row major (the last
dimension changes the fastest), found by the shape and the strides, so most of the operations that change the way of reading the items give a **view** of the same data:

```cs
NDArray<Double> a = NDArray<Double>.Range(6).Reshape(2, 3);   // [[0, 1, 2], [3, 4, 5]]
NDArray<Double> t = a.Transpose();                            // a view: no copy
NDArray<Double> r = a.Row(1);                                 // [3, 4, 5], the same items as a
NDArray<Double> s = a.Slice(1, 0, 2, 2);                      // dimension 1, from 0, 2 items, a step of 2
a[0, 2] = 9;                                                  // r and t see it
```

| | |
|---|---|
| making | `new NDArray<T>(shape)` (zeros), `Zeros`, `Ones`, `Full(value, shape)`, `Identity(n)`, `Range(n)`, `FromArray(data, shape)` (the data is not copied), `FromRows(T[][])` |
| shape | `Rank`, `Length`, `Dimension(axis)`, `Shape`, `Rows`, `Columns`, `IsContiguous` |
| items | `a[i]`, `a[i, j]`, `a[i, j, k]`, `Get(indices)`, `Set(value, indices)`, `Fill(value)` |
| views | `Reshape(shape)` (one dimension can be -1; a copy when the items are not one after the other), `Transpose()`, `Transpose(axes)`, `Slice(axis, start, count, step)`, `Row(i)`, `Column(j)` |
| copies | `Copy()`, `ToArray()` (the items, one after the other) |
| operators | `+ - * /` of two arrays (the items; the shapes are **broadcast** as NumPy does: from the last dimension, the same size or 1), of an array and a number, unary `-` |
| reductions | `Sum()`, `Sum(axis)`, `Mean()`, `Mean(axis)` |
| other | `Equals(other)`, `ToString()` |

A wrong shape is an `ArgumentException`, an index out of the shape an `OutOfRangeException`.

## `Vec<T, N>` and `Mat<T, R, C>`: the sizes are in the types

They are values with the items inline (an inline array: no allocation, no collection), for the small ones: the sizes go from 1 to 32 (`where N >= 1 and N <= 32`, so
`Mat<Double, 40, 2>` is AP5336). The sizes that do not fit are errors of the compiler:

```cs
Mat<Double, 2, 3> a;
Mat<Double, 3, 4> b;
Mat<Double, 2, 4> c = a.Multiply(b);     // the columns of the first are the rows of the second
a.Multiply(a);                           // error: method "Multiply" is not defined
a + b;                                   // error: operator "+" is not defined
```

`Vec`: `FromArray`, `Fill`, `Zero`, `this[i]`, `+ - *` (a number too), `/`, `Dot`, `LengthSquared`, `Sum`, `ToNDArray`. `Mat`: `FromArray` (by rows), `Identity()`, `this[i, j]`,
`+ - *`, `Transpose()` (a `Mat<T, C, R>`), `Row(i)`, `Column(j)`, `ToNDArray`. The products are the extension methods `Multiply` of `FixedExtensions`
(`Mat<R, K>` times `Mat<K, C>`, and a matrix times a `Vec<C>`): a method of a type cannot have a condition on the params of the type, a method that has
its own params can.

## Linear algebra

`Linalg` (static): `Dot(a, b)`, `MatMul(a, b)` (two matrices, a matrix and a vector, a vector and a matrix), `Outer`, `Trace`, `Solve(a, b)`, `Determinant(a)`, `Inverse(a)`.
`LU<T>` (`T : INumber<T>`) is the decomposition P A = L U with the partial pivoting: `IsSingular`, `Determinant`, `Solve(b)` (a vector, or a matrix of vectors),
`Inverse()`, `Factors`, `Permutation`. A singular matrix has the determinant 0 and `Solve` throws `InvalidOperationException`.

### Decompositions of matrices of `Single` and `Double` (`where T : IFloatingPointIeee754<T>`)

| | |
|---|---|
| `QR<T>(a)` | A = Q R by the Householder reflections (a matrix that has at least as many rows as columns): `Q` (m x n), `R` (n x n), `IsFullRank`, `Solve(b)` (the least squares of a vector or a matrix of vectors) |
| `Cholesky<T>(a)` | A = L L^T of a symmetric positive definite matrix (the lower triangle is read): `IsPositiveDefinite`, `L`, `Determinant`, `Solve(b)`, `Inverse()` |
| `SymmetricEigen<T>(a)` | the eigenvalues (ascending) and the eigenvectors (the columns of `Vectors`, orthogonal) of a symmetric matrix, by the rotations of Jacobi (small values keep a small error) |
| `SVD<T>(a)` | A = U diag(S) V^T (the method of Hestenes: the rotations of Jacobi of the columns), any shape: `U` (m x k), `V` (n x k), `Values` (descending), `Rank()`, `Rank(tolerance)`, `Norm2`, `Condition`, `PseudoInverse()`, `Solve(b)` (the solution of the smallest length) |
| `Eigenvalues<T>(a)` | the eigenvalues of any square matrix (Hessenberg form, the QR algorithm with the double shift of Francis): `Real`, `Imaginary` (a pair of complex conjugates has the two parts apart), `AllReal`, and the eigenvector of the eigenvalue k by the inverse iteration: `VectorReal(k)`, `VectorImaginary(k)` (length 1, the largest item real and positive; the vectors of a matrix that is defective or has repeated eigenvalues are not reliable) |

`Linalg` has the short forms: `LeastSquares(a, b)` (the QR when the matrix has a full rank, else the SVD), `Norm(a)` (the length of a vector, the Frobenius norm of a matrix), `Rank(a)`,
`Condition(a)`, `PseudoInverse(a)`, `Eigen(a)`. Times (native, `Double`): QR of 600 x 400 79 ms, Cholesky of 400 x 400 14 ms, SVD of 200 x 200 80 ms, Jacobi eigenvalues of 200 x 200
600 ms, the eigenvalues of a general 300 x 300 1.5 s (that loop is not yet made of pointers).

## Numerical analysis (`System.ScientificComputing.NumericalAnalysis`)

The functions are delegates; `T` is `Single` or `Double`. Note that `Func<TRet, TArgs...>` has the **result first**: a function of one number is `Func<T, T>`, a function of many
variables to a number is `Func<T, NDArray<T>>`, the derivative of a state is `Func<NDArray<T>, T, NDArray<T>>` (takes `t` and `y`). A delegate is a value: it cannot be `null`.

| | |
|---|---|
| `Roots` | `Bisect`, `Brent` (a zero between two points where the signs are opposite), `Newton` (with a derivative, or by finite differences), `Secant` |
| `Differentiation` | `Derivative`, `SecondDerivative`, `Gradient`, `Jacobian` (central finite differences, the step is the cube root of the epsilon) |
| `Integration` | `Quad` (adaptive Gauss-Kronrod of 15 points, the value and the estimate of the error in a `QuadResult<T>`; the limits can be infinite), `Integral` (the value), `Romberg`, `Simpson`, `Trapezoid` (samples) |
| `Optimization` | `GoldenSection`, `Brent` (one variable); `NelderMead`, `BFGS` (the gradient is given or by finite differences) and `LevenbergMarquardt` (the least squares of the residuals: the fit of a model) return an `OptimizeResult<T>` (`X`, `Value`, `Iterations`, `Evaluations`, `Converged`) |
| `Ode` | `Solve`, `SolveAt(times)` (Dormand-Prince 5(4), the step is chosen by the error), `SolveStiff`, `SolveStiffAt` (Rosenbrock of order 2, for the stiff equations): an `OdeSolution<T>` (`Times`, `Values` (a row for each time), `Last`, `Steps`, `Success`) |
| `Interpolator<T>` | `Linear`, `NaturalSpline`, `ClampedSpline`, `Pchip` (the shape of the data is kept) of the points `x` (ascending), `y`: `Evaluate` (a number or an array), `Derivative`, `SecondDerivative`, `Integrate(a, b)` |
| `Polynomial<T>` | the coefficients from the lowest degree; `Evaluate`, `Derivative`, `Integral`, `+ - *`, `Roots()` (the eigenvalues of the companion matrix), `Polynomial.Fit(x, y, degree)`, `FromRoots` |

```cs
Double root = Roots.Brent<Double>(x => Math.Cos(x) - x, 0.0, 1.0);                        // 0.7390851332151607
Double area = Integration.Integral<Double>(x => Math.Exp(-x * x), Double.NegativeInfinity, Double.PositiveInfinity);   // sqrt(pi)
OdeSolution<Double> orbit = Ode.Solve<Double>((t, y) => NDArray<Double>.FromArray(new Double[] { y[1], -y[0] }, 2), 0.0, 20.0, y0);
```

## `Signal`: `Fft`

The discrete Fourier transform of a signal of **any** length (the algorithm of Cooley and Tukey when it is a power of 2, of Bluestein for the others), `Transform(re, im, inverse)` in place,
`Forward(real, imaginary)`, `ForwardReal(signal)`, `Inverse(spectrum)`, `Forward2D`, `Inverse2D`, `Convolve(a, b)` (by the transforms), `Frequencies(n, d)`. The result is a
`Spectrum<T>` (`Real`, `Imaginary`, `Magnitude`, `Phase`). 2^20 values in 350 ms, 100003 values (a prime) in 240 ms.

## `SpecialFunctions`: `Special` (`Double`)

`Gamma`, `LogGamma`, `Beta`, `LogBeta`, `Digamma`, `Factorial`, `Binomial`, `Erf`, `Erfc`, `ErfInv`, the regularized incomplete functions `GammaP`, `GammaQ`, `BetaI` (what the distributions of the probability
are made of). The relative error is about 1e-14.

## Statistics (`System.ScientificComputing.Statistics`)

- **Random numbers**: `RandomGenerator` (base: `NextDouble`, `NextInt`, `NextNormal`, `NextExponential`, `Shuffle`, `Uniform(shape)`, `Normal(shape)`), with `Xoshiro256` (the default choice), `Pcg32` and `MersenneTwister` (MT19937: the same numbers as the standard libraries for the same seed). The same seed gives the same numbers.
- **Descriptive**: `Describe.Mean/Variance/StdDev/Median/Quantile/Percentile/Mode/Skewness/Kurtosis/Covariance/Correlation/SpearmanCorrelation/Ranks/ZScores/CountBins/CovarianceMatrix/CorrelationMatrix` (generic on `IFloatingPointIeee754<T>`; use `Single` or `Double` arrays).
- **Distributions** (`Double`): `Normal, Uniform, Exponential, Gamma, ChiSquared, Beta, StudentT, FisherF, LogNormal, Weibull, Cauchy` (`Pdf`, `Cdf`, `Survival`, `Quantile`, `Mean`, `Variance`, `Sample(generator[, count])`) and the discrete `Bernoulli, Binomial, Poisson, Geometric` (`Pmf`, `Cdf`, `Quantile`, `Sample`). They are made of `Special` (the incomplete gamma and beta functions).
- **Tests**: `HypothesisTests.TTest` (one sample, Welch), `TTestPooled`, `TTestPaired`, `ZTest`, `MeanInterval`, `ChiSquaredFit`, `ChiSquaredIndependence`, `OneWayAnova`, `KolmogorovSmirnov` (against a distribution, or two samples), `MannWhitney`, `CorrelationTest`; the result is a `TestResult` (`Statistic`, `PValue`, `DegreesOfFreedom`).
- **Regression**: `LinearRegression(x, y[, intercept])` (coefficients, standard errors, t statistics, p-values, R squared, adjusted, F test, residuals, `Predict`) and `LogisticRegression` (Newton iterations).

## Automatic differentiation (`System.ScientificComputing.AutoDiff`)

`Dual<T>` is a number with its derivative (the forward mode): the operators `+ - * /` and the comparisons work on it, `DualMath` has `Sin, Cos, Tan, Asin, Acos, Atan, Sinh, Cosh, Tanh, Exp, Log, Sqrt, Abs, Pow`. `AutoDiff.Derivative(f, x)`, `SecondDerivative`, `Gradient(f, x)` (a pass for each variable) and `Jacobian(f, x)` give the exact derivatives (no step of finite differences) of a function written with `Dual` values. The delegates have the result first: `Func<Dual<Double>, Dual<Double>[]>` takes a vector and gives a number.

## Sparse matrices (`System.ScientificComputing.Sparse`)

`SparseMatrix<T>` (CSR): `FromTriplets` (the same place is added), `FromDense`, `Identity`, indexer, `MatVec`, `MatMul` (with a dense matrix), `Transpose`, `Scale`, `+`, `-`, `*`, `Diagonal`, `ToDense`; the solvers `ConjugateGradient` (symmetric positive definite) and `BiCgStab` (any square matrix), with the Jacobi preconditioner, give a `SolveResult<T>` (`X`, `Iterations`, `RelativeResidual`, `Converged`).

## Bessel functions (`SpecialFunctions.Bessel`)

`J(n, x)`, `Y(n, x)`, `I(n, x)` (and `IScaled`), `K(n, x)` for a whole order n; about 1e-15 error (absolute for J and Y, relative for I and K).

## How it is fast

The loops are in `Kernels` and they use **pointers** (`Ptr<Double>`, `Ptr<Single>`: one load or store, no check of the index): the array is not read with `a[i]` (a check of the
index for each item) but through the address of its first item that the kernel takes (`Ptr.AddressOfAny(ref data[offset])`; the pointer lives in the method, the array is
kept alive by it, and the garbage collector does not move objects). Measured (native, a loop over 200 million products): `Double[]` 732 ms, `Span<Double>` 2497 ms, `Ptr<Double>` 136 ms.

The code is generic (`INumberBase<T>`: `T.Zero`, `a + b`); for `Double` and `Single` a branch `if (typeof(T) == typeof(Double))` gives the loop over pointers (the
branch is decided when the method is made for the type). The product of matrices makes the rows of the result by the sums of the rows of the second matrix (the items that
are read are one after the other), in blocks of 64 rows so that they stay in the cache, and the rows are shared by the threads when the work is large (a parallel loop of the language Loom, `<%lm for part in 0 .. parts par { ... } %>`, see lang-lm.md):
512 x 512 of `Double` in 14 ms (19 GFLOP/s, native), the LU of it in 23 ms. The other parallel loops of the library are Loom too: the elementwise operations of the arrays
(`Kernels.Binary`, `BinaryScalar`: blocks of items, from 131072 items) and the product of a sparse matrix with a vector (blocks of rows, from 131072 items of the matrix); their results
do not depend on the blocks. The transforms of the rows and of the columns of a 2D transform (`Fft.Forward2D`, `Inverse2D`) are parallel loops too, from 16384 items. The functions of the
numbers (`Math.Sin`, `Math.Sqrt` ...) are not calls of the runtime in a native program (the instructions of the processor and the functions of the C library: a call of the
runtime takes the lock of the runtime, one thread at a time), so a parallel loop can call them; the creation of objects and strings is done from a run of cells of the thread, without the lock (see gc.md), and the functions of the runtime that use its tables (the reflection, the console, the files) still take it.
In the interpreter one thread runs at a time: a parallel loop gives no gain there.

## Complex

`Complex` (System.Numerics, in the core library) implements `INumberBase<Complex>`, so `NDArray<Complex>` works: the arithmetic, `Sum`, `MatMul`, `Trace` and the other functions that need `INumberBase<T>`. `Complex.Abs` gives a `Double` (as in .NET); through the generic math (`T.Abs`) it gives a `Complex` with the modulus as the real part.

`LU<T>`, `Linalg.Solve`, `Linalg.Determinant` and `Linalg.Inverse` need `INumberBase<T>` only: the pivot is the item of the largest modulus (`Kernels.Modulus`), so they work for `Complex` too. `Fft.Forward(NDArray<Complex>)` and `Fft.Inverse(NDArray<Complex>)` transform a vector of Complex numbers (any length); `Forward2D` and `Inverse2D` of an `NDArray<Complex>` transform a matrix.

`ComplexQR(a)` (A = Q R by Householder reflections, `Q^H Q = I`, the diagonal of R is complex; `Q`, `R`, `IsFullRank`, `Solve(b)` = least squares; `Linalg.LeastSquares` has an overload) and `ComplexCholesky(a)` (A = L L^H of a hermitian positive definite matrix: `IsPositiveDefinite`, `L`, `Determinant` (a Double), `Solve`, `Inverse`) are classes of Complex only, not generic.

`ComplexSVD(a)` (A = U diag(S) V^H by the one sided Jacobi with a phase turn of each pair; any shape; `U`, `V`, `Values` (Double, descending), `Rank()`, `Norm2`, `Condition`, `PseudoInverse()`, `Solve(b)`; `Linalg.PseudoInverse` and `Linalg.Rank` have overloads).

`ComplexEigenvalues(a)` (also `Linalg.Eigen(a)` of an `NDArray<Complex>`): the eigenvalues of any square complex matrix (Householder reduction to the Hessenberg form, the QR algorithm with the shift of Wilkinson and the rotations of Givens): `Count`, `Values`, `Vector(k)`, `Vectors` (the columns; inverse iteration, length 1, the largest item real and positive; not reliable for a defective matrix).

## Matrix functions, norms, banded solvers (`LinearAlgebra/MatrixFunctions.cs`)

`Linalg.Norm1`, `NormInf`, `Condition1` (exact), `ConditionEstimate1` (Hager/Higham, two LUs, a lower bound within a factor ~3), `ConditionInf`, `Kron`, `MatrixPower(a, k)` (negative k: the inverse), `Expm` (Pade 13 with scaling and squaring), `Sqrtm` (Denman-Beavers; no eigenvalue that is a negative real number), `Logm` (inverse scaling and squaring + the series of log(1 + x)), `SolveTriangular(t, b, lower, unit)`, `SolveTridiagonal(lower, diag, upper, b)`, `SolveBanded(a, kl, ku, b)` (elimination with exchange of rows in the band: n kl (kl + ku)).

## Signal (`Signal/Transforms.cs`)

`Fft.ForwardND/InverseND` (any number of axes; `Spectrum<T>` or `NDArray<Complex>`), `Dct.Forward/Inverse` (orthonormal type II / III, by one FFT of n values; `Forward2D/Inverse2D`), `Window.Rectangular/Bartlett/Hann/Hamming/Blackman/BlackmanHarris/Kaiser/Gaussian/Tukey` (symmetric, or `periodic = true`), `Window.Apply`.

## Sparse direct solvers and preconditioners (`Sparse/Factorizations.cs`)

`SparseLU<T>(a, ordering)` (left-looking, partial pivoting, dense work vector; `Solve`, `Determinant`, `IsSingular`, `FactorCount`), `SparseCholesky<T>(a, ordering)`, `SparseMatrix<T>.ReverseCuthillMcKee()` (the ordering), `IPreconditioner<T>` with `DiagonalPreconditioner`, `IncompleteLU` (ILU(0)) and `IncompleteCholesky` (IC(0)); `ConjugateGradient` and `BiCgStab` have overloads that take a preconditioner. `ComplexSparseMatrix` (CSR of `Complex`: `FromTriplets`, `FromDense`, `MatVec`, `Transpose`, `ConjugateTranspose`, `Solve` (the real system 2n x 2n by `SparseLU`), `SolveIterative`).

## Special functions of a fractional order / complex argument (`Special/BesselFractional.cs`)

`Bessel.J/Y/I/K(Double nu, Double x)` (any real order, x > 0; Steed + Temme), `Airy.Ai/Bi`, `ComplexSpecial.Gamma/LogGamma/Digamma` (Lanczos, reflection, Stirling).

## Not yet

The `Complex` versions are classes of their own (`Complex` is not `IFloatingPointIeee754<T>`); there is no generic one. No Bessel functions of a complex argument, no complex erf; no sparse ordering better than reverse Cuthill-McKee (no minimum degree); `ConditionEstimate1` is for dense matrices only.

## 已知缺陷修复（第七轮）

- 特征向量：重特征值（簇）的向量对已算出的同簇向量做正交化，残差检查不通过则退回原向量（实数、复数版相同）。
- `Complex * Int32` 重载二义性：`__compare_better` 现在也考虑类型自己声明的隐式转换。
- `Math.Max/Min` 增加 `Double`、`Single`、`Int64` 的非泛型重载，支持混合类型调用。
- `.apl` 现在保存泛型约束（类型和方法，表 `generic_constraint`，复用 `super_type` 表存约束的类型），跨程序集调用也检查约束：`Describe.Mean(NDArray<Int32>)`、`Dual<Int32>` 编译期报 AP6101。
- 编译器已修：泛型方法里对泛型类的索引器/属性做复合赋值（`r[i, j] -= x`、`r[i]++`，T 为类型参数）。原因是复合赋值的值按“局部变量在下面等着”的协议编译，而 setter 没有；现在值按普通运算符调用的结果作为 setter 的实参（`ctx.overload_assign_argument`），并跳过“值被丢弃”的临时局部变量。测试 `interface/generic_compound_index.cs`。赋值的值当操作数用（`T r = (b[0] = x)`、`T r = b[i]++`）也已修：值先存进临时变量，再传给 setter，并作为表达式的值；一元 `++`/`--` 不再算“调用结果”，后置形式先保存旧值。

## OpenBLAS (optional)

`Linalg.MatMul` of `Double` and `Single`, `Linalg.Dot` and `Linalg.Solve` of `Double` call OpenBLAS (`cblas_dgemm`, `cblas_sgemm`, `cblas_ddot`,
`LAPACKE_dgesv`) when it is installed and the sizes are not small (a product of 32768 operations or more, a vector of 4096 items, a system of 32
unknowns); it is called through `[DllImport]` (see [ffi.md](ffi.md)), the matrices are in rows and are not copied. Put the directory of `libopenblas` in the `PATH` or in
`APRIL_LIB_PATH`. Without it the library does the work itself, with the same results (the sums are in another order). `NativeBlas.IsAvailable` tells whether it was found,
`NativeBlas.Enabled = false` (or `APRIL_NO_BLAS`) does without it. On this machine (the JIT): the product of two 1500 x 1500 matrices 91 ms by the library, 28 ms by OpenBLAS; a system of 500
unknowns 150 ms, 30 ms.
