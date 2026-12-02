// Complex numbers: the LU decomposition (Solve, Determinant, Inverse) and the FFT of a vector of Complex.

/* EXPECT

(2, 0)
True True
True
(0, 0) (4, 0) (0, 0) (0, 0)
True 4 True
True True

*/

import System;
import System.ScientificComputing;

using System;
using System.Numerics;
using System.ScientificComputing;
using System.ScientificComputing.LinearAlgebra;
using System.ScientificComputing.Signal;

class Program
{
    static Double Distance(NDArray<Complex> a, NDArray<Complex> b)
    {
        Double worst = 0;
        for (Int32 k = 0; k < a.Length; k++)
            worst = Math.Max(worst, (a[k] - b[k]).Magnitude);

        return worst;
    }

    [EntryPoint]
    public static void Main()
    {
        Complex i = new Complex(0, 1);

        NDArray<Complex> m = NDArray<Complex>.FromArray(new Complex[] { 1, i, i, 1 }, 2, 2);
        Complex det = Linalg.Determinant(m);
        Console.WriteLine("(" + Math.Round(det.Real, 12) + ", " + Math.Round(det.Imaginary, 12) + ")");

        // A 5 x 5 system: A x = b, then the solution is x.
        Int32 n = 5;
        NDArray<Complex> a = new NDArray<Complex>(n, n);
        NDArray<Complex> x = new NDArray<Complex>(n);
        for (Int32 r = 0; r < n; r++)
        {
            x[r] = new Complex(r + 1, 1 - r);
            for (Int32 c = 0; c < n; c++)
                a[r, c] = new Complex(Math.Sin(r * 3 + c * 7 + 1), Math.Cos(r * 5 - c * 2 + 3)) + (r == c? 3.0 : 0.0);
        }

        NDArray<Complex> b = Linalg.MatMul(a, x.Reshape(n, 1)).Reshape(n);
        NDArray<Complex> solved = Linalg.Solve(a, b);
        NDArray<Complex> product = Linalg.MatMul(a, Linalg.Inverse(a));
        Double identityError = 0;
        for (Int32 r = 0; r < n; r++)
            for (Int32 c = 0; c < n; c++)
                identityError = Math.Max(identityError, (product[r, c] - (r == c? Complex.One : Complex.Zero)).Magnitude);

        Console.WriteLine((Distance(solved, x) < 1e-10) + " " + (identityError < 1e-10));

        // The pivot is the largest modulus: a zero on the diagonal.
        NDArray<Complex> swap = NDArray<Complex>.FromArray(new Complex[] { 0, 1, i, 0 }, 2, 2);
        NDArray<Complex> rhs = NDArray<Complex>.FromArray(new Complex[] { 3, 4 }, 2);
        NDArray<Complex> sw = Linalg.Solve(swap, rhs);
        Console.WriteLine(Distance(sw, NDArray<Complex>.FromArray(new Complex[] { new Complex(0, -4), 3 }, 2)) < 1e-12);

        // The FFT of i^k is 4 at the frequency 1.
        NDArray<Complex> signal = NDArray<Complex>.FromArray(new Complex[] { 1, i, -1, -i }, 4);
        NDArray<Complex> f = Fft.Forward(signal);
        String text = "";
        for (Int32 k = 0; k < 4; k++)
            text += (k > 0? " " : "") + "(" + Math.Round(f[k].Real, 12) + ", " + Math.Round(f[k].Imaginary, 12) + ")";
        Console.WriteLine(text.Replace("-0", "0"));

        // A length that is not a power of 2, and the way back.
        NDArray<Complex> odd = new NDArray<Complex>(7);
        for (Int32 k = 0; k < 7; k++)
            odd[k] = new Complex(Math.Sin(k + 1), k * 0.5);

        NDArray<Complex> back = Fft.Inverse(Fft.Forward(odd));
        Console.WriteLine((Distance(back, odd) < 1e-12) + " " + Math.Round(Fft.Forward(NDArray<Complex>.FromArray(new Complex[] { 1, 1, 1, 1 }, 4))[0].Real) + " " + (Fft.Forward(odd).Length == 7));

        // The 2D transform: a matrix of 3 x 4 against the definition, and the way back.
        NDArray<Complex> g = new NDArray<Complex>(3, 4);
        for (Int32 r = 0; r < 3; r++)
            for (Int32 c = 0; c < 4; c++)
                g[r, c] = new Complex(Math.Sin(r * 4 + c), r - c);

        NDArray<Complex> gf = Fft.Forward2D(g);
        Double definition = 0;
        for (Int32 u = 0; u < 3; u++)
            for (Int32 v = 0; v < 4; v++)
            {
                Complex sum = Complex.Zero;
                for (Int32 r = 0; r < 3; r++)
                    for (Int32 c = 0; c < 4; c++)
                        sum += g[r, c] * Complex.FromPolarCoordinates(1, -2 * Math.PI * ((Double)(u * r) / 3 + (Double)(v * c) / 4));

                definition = Math.Max(definition, (sum - gf[u, v]).Magnitude);
            }

        NDArray<Complex> gb = Fft.Inverse2D(gf);
        Double round = 0;
        for (Int32 r = 0; r < 3; r++)
            for (Int32 c = 0; c < 4; c++)
                round = Math.Max(round, (gb[r, c] - g[r, c]).Magnitude);

        Console.WriteLine((definition < 1e-10) + " " + (round < 1e-12));
    }
}
