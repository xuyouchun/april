// The language sci: lambdas and functions as arguments (quad, fzero, ode, ...), the functions that give several results ([Q, R] = qr(A);), special functions and signals.

/* EXPECT

True True True True
True True True True True True
True True True True
True True True
True 33 True
True True True True True
[1, 2, 3] [1, 2, 0] 3 11
[[1, 2, 3],
[1, 2, 3]] [[10, 10, 10],
[20, 20, 20]]
24 [1, 1, 2] 120 10 1 True True True True
True True True True True True 14

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        NDArray<Double> A = <%sci [1, 2; 3, 4] %>;
        NDArray<Double> S = <%sci [2, 1; 1, 2] %>;
        NDArray<Double> v = <%sci [3, 1, 2] %>;

        // A function of a number: a lambda, or a fn of the block.
        Console.WriteLine(<%sci abs(quad(x => x ^ 2, 0, 3) - 9) < 1e-9 %> + " " + <%sci abs(quad((x) => sin(x), 0, pi) - 2) < 1e-9 %>
                          + " " + <%sci fn sq(x) { return x * x; } abs(quad(sq, 0, 3) - 9) < 1e-9 %> + " " + <%sci abs(simpson(x => x ^ 2, 0, 3, 10) - 9) < 1e-9 %>);
        Console.WriteLine(<%sci abs(fzero(x => x ^ 2 - 2, 0, 2) - sqrt(2)) < 1e-9 %> + " " + <%sci abs(bisect(x => x ^ 2 - 2, 0, 2) - sqrt(2)) < 1e-6 %>
                          + " " + <%sci abs(newton(x => x ^ 2 - 2, 1) - sqrt(2)) < 1e-9 %> + " " + <%sci abs(newton(x => x ^ 2 - 2, x => 2 * x, 1) - sqrt(2)) < 1e-9 %>
                          + " " + <%sci abs(secant(x => x ^ 2 - 2, 1, 2) - sqrt(2)) < 1e-9 %> + " " + <%sci abs(fmin(x => (x - 1) ^ 2, -3, 3) - 1) < 1e-6 %>);
        Console.WriteLine(<%sci abs(deriv(x => x ^ 3, 2) - 12) < 1e-5 %> + " " + <%sci abs(deriv2(x => x ^ 3, 2) - 12) < 1e-3 %> + " " + <%sci norm(grad(x => x[0] ^ 2 + x[1] ^ 2, [1, 2]) - [2, 4]) < 1e-5 %>
                          + " " + <%sci norm(jacobian(x => [x[0] * x[1], x[0] + x[1]], [2, 3]) - [3, 2; 1, 1]) < 1e-5 %>);

        // Minimums of a function of a vector.
        Console.WriteLine(<%sci norm(fminsearch(x => (x[0] - 1) ^ 2 + (x[1] - 2) ^ 2, [0, 0]) - [1, 2]) < 1e-3 %> + " " + <%sci norm(fminunc(x => (x[0] - 1) ^ 2 + (x[1] - 2) ^ 2, [0, 0]) - [1, 2]) < 1e-3 %>
                          + " " + <%sci norm(lsqnonlin(x => [x[0] - 1, x[1] - 2], [0, 0]) - [1, 2]) < 1e-3 %>);

        // An equation y' = f(t, y): y'' = -y.
        NDArray<Double> sol = <%sci ode((t, y) => [y[1], -y[0]], 0, 1, [1, 0]) %>;
        Console.WriteLine(<%sci norm(sol[end - 1, :] - [cos(1), -sin(1)]) < 1e-4 %>
                          + " " + <%sci let [t, z] = ode((t, y) => [y[1], -y[0]], [0, 0.5, 1], [1, 0]); rows(z) + len(t) * 10 %>
                          + " " + <%sci let [t, z] = ode((t, y) => [y[1], -y[0]], [0, 0.5, 1], [1, 0]); abs(z[2, 0] - cos(1)) < 1e-4 %>);

        // The functions that give several results.
        Console.WriteLine(<%sci let [Q, R] = qr(A); norm(Q * R - A) < 1e-12 && norm(Q' * Q - eye(2)) < 1e-12 %> + " " + <%sci let [L, U, P] = lu(A); norm(P * A - L * U) < 1e-12 %>
                          + " " + <%sci let [V, D] = eig(A); norm(A * V - V * D) < 1e-10 %> + " " + <%sci let [W, E] = eigsym(S); norm(S * W - W * E) < 1e-12 %>
                          + " " + <%sci let [X, Z, Y] = svd(A); norm(X * Z * Y' - A) < 1e-10 %>);
        Console.WriteLine(<%sci let [s, k] = sort(v); s %> + " " + <%sci let [s, k] = sort(v); k %> + " " + <%sci let [m, k] = max(v); m + k * 10 %> + " " + <%sci let [m, k] = min(v); m + k * 10 %>);
        NDArray<Double> GX;
        NDArray<Double> GY;
        <%sci [GX, GY] = meshgrid([1, 2, 3], [10, 20]); %>;
        Console.WriteLine(GX + " " + GY);

        // The special functions.
        Console.WriteLine(<%sci gamma(5) %> + " " + <%sci gamma([1, 2, 3]) %> + " " + <%sci factorial(5) %> + " " + <%sci nchoosek(5, 2) %> + " " + <%sci besselj(0, 0) %> + " " + <%sci abs(beta(2, 3) - 1 / 12) < 1e-12 %>
                          + " " + <%sci abs(erf(1) - 0.8427007929497149) < 1e-9 %> + " " + <%sci abs(gammaln(1)) < 1e-12 %> + " " + <%sci abs(erfc(0.5) + erf(0.5) - 1) < 1e-12 %>);

        // The signals.
        Console.WriteLine(<%sci norm(real(fft2(A)) - [10, -2; -4, 0]) < 1e-12 %> + " " + <%sci norm(real(ifft2(fft2(A))) - A) < 1e-12 %> + " " + <%sci norm(conv([1, 2, 3], [0, 1]) - [0, 1, 2, 3]) < 1e-12 %>
                          + " " + <%sci norm(fftfreq(4, 1) - [0, 0.25, -0.5, -0.25]) < 1e-12 %> + " " + <%sci norm(idct(dct(v)) - v) < 1e-12 %> + " " + <%sci norm(hann(5) - [0, 0.5, 1, 0.5, 0]) < 1e-12 %>
                          + " " + <%sci len(hamming(8)) + len(blackman(6)) %>);
    }
}
