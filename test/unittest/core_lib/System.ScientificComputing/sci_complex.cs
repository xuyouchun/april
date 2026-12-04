// The language sci: complex numbers (2i, 1 + 2i), arrays of them, and what works with them: the operators, the functions, the indexes, the statements.

/* EXPECT

(0, 2)
(1, 2)
(10, 2.5)
3
(5, 5)
(6, 8)
(0.24, -0.32)
(-7, 24)
(3, -4)
(-2, -4)
[[(7, 1), (10, 2)],
[(12, 3), (16, 6)]]
[[(1, 7), (10, 0)],
[(3, 15), (22, 0)]]
[[(1, 1), (4, 0)],
[(0, 9), (16, 0)]]
[[(2, 1), (3, 0)],
[(1, 3), (5, 0)]]
[[(0, -1), (-1, 0)],
[(1, -3), (-3, 0)]]
[[(3, 4), (6, 8)],
[(9, 12), (12, 16)]]
[[(0, 8), (10, 2)],
[(-3, 15), (16, 6)]]
[[(0, 2), (4, 0)],
[(-9, 0), (16, 0)]]
[[(1, -1), (0, -3)],
[(2, 0), (4, 0)]]
[[(1, 1), (0, 3)],
[(2, 0), (4, 0)]]
[[1, 3],
[2, 4]]
[[(1, 0), (0, 2)],
[(3, 0), (4, 0)]]
[[(1, 1), (2, 0), (0, 0)],
[(0, 3), (4, 0), (1, 0)]]
[[(1, 1), (2, 0)],
[(0, 3), (4, 0)],
[(0, 1), (0, 2)]]
(4, -2)
True
True
(5, 1)
[[0, 0],
[0, 1]]
[[0, 1],
[1, 1]]
True
True False
[[1, 2],
[0, 4]]
[[1, 0],
[3, 0]]
[[(1, -1), (2, 0)],
[(0, -3), (4, 0)]]
5 1.5707963267948966 7 0
(1, 2)
[(1, 3), (2, 4)]
(0, 2)
True
True
(7, 4) (1.75, 1) 5 (0, 1)
[(1, 0), (1, 0), (1, 0), (1, 0)]
True
(0, 3) (4, 0)
[(1, 1), (2, 0)]
(7, 4)
[(2, 0), (0, 4)]
True

*/

import System;
import System.ScientificComputing;

using System;
using System.Numerics;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Complex z = new Complex(3, 4);
        NDArray<Complex> Z = <%sci [1 + 1i, 2; 3i, 4] %>;
        NDArray<Double> R = <%sci [1, 2; 3, 4] %>;

        // The literals, and the numbers that are real stay Double.
        Console.WriteLine(<%sci 2i %>);
        Console.WriteLine(<%sci 1 + 2i %>);
        Console.WriteLine(<%sci 2.5i + 1e1 %>);
        Console.WriteLine(<%sci 1 + 2 %>);
        Console.WriteLine(<%sci (1 + 2i) * (3 - 1i) %>);

        // A number of the host and numbers: the four operations, the power (a whole power is exact).
        Console.WriteLine(<%sci z * 2 %>);
        Console.WriteLine(<%sci 2 / z %>);
        Console.WriteLine(<%sci z ^ 2 %>);
        Console.WriteLine(<%sci z' %>);
        Console.WriteLine(<%sci -z + 1 %>);

        // Arrays of Complex and of Double go together.
        Console.WriteLine(<%sci Z * R %>);
        Console.WriteLine(<%sci R * Z %>);
        Console.WriteLine(<%sci Z .* R %>);
        Console.WriteLine(<%sci Z + 1 %>);
        Console.WriteLine(<%sci 1 - Z %>);
        Console.WriteLine(<%sci z * R %>);
        Console.WriteLine(<%sci Z ^ 2 %>);
        Console.WriteLine(<%sci Z .^ 2 %>);

        // ' is the conjugate transpose, .' the transpose.
        Console.WriteLine(<%sci Z' %>);
        Console.WriteLine(<%sci Z.' %>);
        Console.WriteLine(<%sci R.' %>);

        // The literals that have both: [1, 2i], and a vector and a matrix.
        Console.WriteLine(<%sci [1, 2i; 3, 4] %>);
        Console.WriteLine(<%sci [Z, [0; 1]] %>);
        Console.WriteLine(<%sci [Z; [1i, 2i]] %>);

        // The linear algebra: det, inv, solve and \.
        Console.WriteLine(<%sci det(Z) %>);
        Console.WriteLine(<%sci max(abs(Z * (Z \ [1; 1]) - [1; 1])) < 1e-12 %>);
        Console.WriteLine(<%sci max(abs(Z * inv(Z) - eye(2))) < 1e-12 %>);
        Console.WriteLine(<%sci trace(Z) %>);

        // The comparisons: equal or not (an array of 1 and 0), and no order.
        Console.WriteLine(<%sci Z == Z' %>);
        Console.WriteLine(<%sci Z != 1 + 1i %>);
        Console.WriteLine(<%sci z == 3 + 4i %>);
        Console.WriteLine(<%sci isequal(Z, Z) %> + " " + <%sci isequal(Z, R) %>);

        // The parts.
        Console.WriteLine(<%sci real(Z) %>);
        Console.WriteLine(<%sci imag(Z) %>);
        Console.WriteLine(<%sci conj(Z) %>);
        Console.WriteLine(<%sci abs(3 + 4i) %> + " " + <%sci arg(1i) %> + " " + <%sci real(7) %> + " " + <%sci imag(7) %>);
        Console.WriteLine(<%sci complex(1, 2) %>);
        Console.WriteLine(<%sci complex([1, 2], [3, 4]) %>);

        // The functions of the library, for Complex.
        Console.WriteLine(<%sci sqrt(-4 + 0i) %>);
        Console.WriteLine(<%sci abs(exp(1i * pi) + 1) < 1e-12 %>);
        Console.WriteLine(<%sci max(abs(abs(exp(1i * linspace(0, 1, 3))) - 1)) < 1e-12 %>);
        Console.WriteLine(<%sci sum(Z) %> + " " + <%sci mean(Z) %> + " " + <%sci norm([3, 4i]) %> + " " + <%sci dot([1i, 2], [1, 1i]) %>);

        // The Fourier transform.
        Console.WriteLine(<%sci fft([1, 0, 0, 0]) %>);
        Console.WriteLine(<%sci max(abs(ifft(fft([1, 2, 3])) - [1, 2, 3])) < 1e-12 %>);

        // The indexes and the statements.
        Console.WriteLine(<%sci Z[1, 0] %> + " " + <%sci Z[end - 1, end - 1] %>);
        Console.WriteLine(<%sci Z[0, :] %>);
        Console.WriteLine(<%sci let s = 0i; for x in Z { s += x; } s %>);
        Console.WriteLine(<%sci let V = [0i, 0i]; V[0] = 1; V[1] = 2i; V *= 2; V %>);
        Console.WriteLine(<%sci fn rotate(w: carray, turn): carray { return w * exp(1i * turn); } max(abs(rotate([1, 1i], pi) + [1, 1i])) < 1e-12 %>);
    }
}
