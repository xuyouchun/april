/*
 *  System.ScientificComputing.dll
 *
 *  Blas: the functions of OpenBLAS (or of another BLAS / LAPACK that has the interface of C), called by DllImport. The library is looked for when it is
 *  first needed (libopenblas, openblas, libblas ...: put its directory in the PATH or in APRIL_LIB_PATH); when it is not there, or when the environment variable
 *  APRIL_NO_BLAS is set, nothing is called and the code of the library (the loops of Kernels, the decompositions) does the work, with the same results
 *  (the sums are made in another order: the results can differ in the last digits).
 *
 *  What is passed to C is the address of the array (Ptr.AddressOfAny(ref a[i])): the array is kept alive by the method that has the address, while
 *  the function runs. The matrices are in rows (CblasRowMajor), as the arrays of the library are: nothing is copied.
 */

import System;

using System;
using System.Numerics;
using System.Runtime;
using System.Runtime.InteropServices;

////////// ////////// ////////// ////////// //////////

// Whether the native library is used, for the users of the library and for the tests.
public static class NativeBlas
{
    // Whether a BLAS was found.
    public static Boolean IsAvailable => Blas.IsAvailable;

    // Whether it is used (true by default when it is available): false makes the library do the work itself.
    public static Boolean Enabled
    {
        get { return Blas.Enabled; }
        set { Blas.Enabled = value; }
    }
}

////////// ////////// ////////// ////////// //////////

internal static class Blas
{
    private const String Library = "libopenblas|openblas|libopenblas64_|openblas64_|libblas.so.3|libblas|libcblas";

    private const Int32 RowMajor = 101, NoTrans = 111;

    // The products that have fewer operations are made by the library itself (the call has a cost, the arrays are small).
    private const Int64 GemmWork = 32768;
    private const Int32 DotLength = 4096;
    private const Int32 SolveSize = 32;

    [DllImport(Library)]
    private static extern void cblas_dgemm(Int32 order, Int32 transA, Int32 transB, Int32 m, Int32 n, Int32 k, Double alpha, Ptr a, Int32 lda, Ptr b, Int32 ldb,
                                           Double beta, Ptr c, Int32 ldc);

    [DllImport(Library)]
    private static extern void cblas_sgemm(Int32 order, Int32 transA, Int32 transB, Int32 m, Int32 n, Int32 k, Single alpha, Ptr a, Int32 lda, Ptr b, Int32 ldb,
                                           Single beta, Ptr c, Int32 ldc);

    [DllImport(Library)]
    private static extern Double cblas_ddot(Int32 n, Ptr x, Int32 incx, Ptr y, Int32 incy);

    [DllImport(Library)]
    private static extern Single cblas_sdot(Int32 n, Ptr x, Int32 incx, Ptr y, Int32 incy);

    [DllImport(Library)]
    private static extern Int32 LAPACKE_dgesv(Int32 order, Int32 n, Int32 nrhs, Ptr a, Int32 lda, Ptr ipiv, Ptr b, Int32 ldb);

    // 0 not known yet, 1 available, -1 not.
    private static Int32 __state;

    private static Boolean __enabled = true;

    public static Boolean Enabled
    {
        get { return __enabled; }
        set { __enabled = value; }
    }

    public static Boolean IsAvailable
    {
        get
        {
            if (__state == 0)
                __state = __Probe()? 1 : -1;

            return __state > 0;
        }
    }

    private static Boolean __Probe()
    {
        if (Environment.GetEnvironmentVariable("APRIL_NO_BLAS") != null)
            return false;

        try
        {
            cblas_ddot(0, Ptr.Null, 1, Ptr.Null, 1);
            return true;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }

    private static Boolean __Use => __enabled && IsAvailable;

    // c (m x n) = a (m x p) b (p x n); the three are in rows, and begin at the offsets. false when the library does not do it (the caller does).
    public static Boolean TryGemm<T>(T[] c, Int32 co, T[] a, Int32 ao, T[] b, Int32 bo, Int32 m, Int32 n, Int32 p) where T : INumberBase<T>
    {
        if ((Int64)m * n * p < GemmWork)
            return false;

        if (typeof(T) == typeof(Double))
        {
            if (!__Use)
                return false;

            cblas_dgemm(RowMajor, NoTrans, NoTrans, m, n, p, 1.0, Ptr.AddressOfAny(ref a[ao]), p, Ptr.AddressOfAny(ref b[bo]), n, 0.0, Ptr.AddressOfAny(ref c[co]), n);
            return true;
        }

        if (typeof(T) == typeof(Single))
        {
            if (!__Use)
                return false;

            cblas_sgemm(RowMajor, NoTrans, NoTrans, m, n, p, 1.0f, Ptr.AddressOfAny(ref a[ao]), p, Ptr.AddressOfAny(ref b[bo]), n, 0.0f, Ptr.AddressOfAny(ref c[co]), n);
            return true;
        }

        return false;
    }

    // The dot product of two vectors of n items that are one after the other; false when the library does not do it.
    public static Boolean TryDot<T>(T[] a, Int32 ao, T[] b, Int32 bo, Int32 n, out Double result) where T : INumberBase<T>
    {
        result = 0;

        if (n < DotLength || typeof(T) != typeof(Double) || !__Use)
            return false;

        result = cblas_ddot(n, Ptr.AddressOfAny(ref a[ao]), 1, Ptr.AddressOfAny(ref b[bo]), 1);
        return true;
    }

    // Solves a x = b for a square matrix a (n x n) and b (n x nrhs), in rows; the arrays are overwritten (a by its factors, b by x). false when the library
    // does not do it, or when the matrix is singular (the caller does the same by its own way, and tells what is wrong).
    public static Boolean TrySolve<T>(T[] a, T[] b, Int32 n, Int32 nrhs) where T : INumberBase<T>
    {
        if (n < SolveSize || typeof(T) != typeof(Double) || !__Use)
            return false;

        Int32[] pivots = new Int32[n];
        Int32 info = LAPACKE_dgesv(RowMajor, n, nrhs, Ptr.AddressOfAny(ref a[0]), n, Ptr.AddressOfAny(ref pivots[0]), Ptr.AddressOfAny(ref b[0]), nrhs);

        return info == 0;
    }
}
