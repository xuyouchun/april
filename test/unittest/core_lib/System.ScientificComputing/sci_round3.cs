// The language sci: comparisons that broadcast, the order of complex numbers (floor, ceil, round, min, max, < >), `for ... step`, ``sci { statements }, a lambda in a `let`, S[i, j] = x
// of a sparse matrix, the product of sparse matrices, and cg of a complex matrix.

/* EXPECT

[[0, 0, 0],
[1, 1, 0]]
[[0, 0, 1],
[0, 1, 1]]
[[0, 0, 0],
[1, 1, 0]]
[[1, 1, 1],
[0, 0, 0]]
[[1, 0],
[0, 1]]
(1, 2) [(1, 3), (-0, -0)]
(3, 0) (1, 1) (2, 0)
[1, 0] True
20 10741 18 12
5 10
9 2
7.5 13 11 2
[[4, 0, 5],
[1, 7, 0],
[9, 0, 3]] 6
[[(0, 0), (0, 2)],
[(0, 0), (2, 0)]] 2
True 8
True True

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
        // The comparisons and & | of arrays of the shapes that can be broadcast (a row, a column).
        NDArray<Double> A = <%sci [1, 2, 3; 4, 5, 6] %>;
        Console.WriteLine(<%sci A > [2, 4, 9] %>);
        Console.WriteLine(<%sci A > [2; 4] %>);
        Console.WriteLine(<%sci (A > [2, 4, 9]) & (A < 6) %>);
        Console.WriteLine(<%sci A == [1, 2, 3] %>);
        Console.WriteLine(<%sci [1i, 2] == [1i; 2] %>);

        // Complex: floor ceil round of the two parts, min and max by the magnitude, < > by the real part.
        Console.WriteLine(<%sci floor(1.5 + 2.5i) %> + " " + <%sci round([1.4 + 2.6i, -0.5i]) %>);
        Console.WriteLine(<%sci max([1 + 1i, 3, -2i]) %> + " " + <%sci min(1 + 1i, 2) %> + " " + <%sci max(1, 2 + 0i) %>);
        Console.WriteLine(<%sci [1 + 5i, 2 - 5i] < 2 %> + " " + <%sci 2 + 1i > 1 %>);

        // for i in a .. b step s (not a keyword: step can be a variable).
        Double step = 3;
        Console.WriteLine(<%sci let s = 0; for i in 0 .. 10 step 2 { s += i; } s %> + " "
                          + <%sci let s = 0; for i in 10 .. 0 step -3 { s = s * 10 + i; } s %> + " "
                          + <%sci let s = 0; for i in 0 .. 10 step step { s += i; } s %> + " "
                          + <%sci let s = 0; for i in 0 .. 3 { s += i + step; } s %>);

        // ``sci { statements }: a statement of the host, or a block that has a value.
        Double x = 1;
        Double y = 0;
        ``sci { x += 4; y = x * 2; };
        Console.WriteLine(x + " " + y);
        Double z = ``sci { let a = 3; a * a };
        Console.WriteLine(z + " " + ``sci 4 / 2);

        // A lambda in a let: numbers, with one or more params, a body with statements.
        Console.WriteLine(<%sci let g = x => x * 3; quad(g, 0, 1) + g(2) %> + " "
                          + <%sci let h = (a, b) => a * b + 1; h(3, 4) %> + " "
                          + <%sci let k = x => { let y = x * 2; y + 1 }; k(5) %> + " "
                          + <%sci let m = (a, b) => { return a - b; }; m(5, 3) %>);

        // A sparse matrix that is changed, and its product with a sparse matrix, and cg of a complex matrix.
        NDArray<Double> D = <%sci [4, 1, 0; 1, 3, 0; 0, 0, 2] %>;
        var S = <%sci sparse(D) %>;
        <%sci S[0, 2] = 5; S[1, 1] = 7; S[2, 2] += 1; S[0, 1] = 0; S[end - 1, 0] = 9; %>;
        Console.WriteLine(<%sci full(S) %> + " " + <%sci nnz(S) %>);
        var C = <%sci sparse([1, 0; 0, 2] + 0i) %>;
        <%sci C[0, 1] = 2i; C[0, 0] = 0; %>;
        Console.WriteLine(<%sci full(C) %> + " " + <%sci nnz(C) %>);

        NDArray<Double> B = <%sci [1, 0, 2; 0, 5, 0; 3, 0, 1] %>;
        var P = <%sci sparse(D) %>;
        var Q = <%sci sparse(B) %>;
        Console.WriteLine(<%sci norm(full(P * Q) - D * B) < 1e-12 %> + " " + <%sci nnz(P * Q) %>);
        NDArray<Complex> H = <%sci [2, 1i; -1i, 3] %>;
        var CS = <%sci sparse(H) %>;
        Console.WriteLine(<%sci norm(full(CS * CS) - H * H) < 1e-12 %> + " " + <%sci let w = cg(CS, [1 + 1i, 2]); norm(H * w - [1 + 1i, 2]) < 1e-8 %>);
    }
}
