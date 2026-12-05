// The language sci: sparse matrices (sparse, speye, full, nnz, S * x, S \ b, cg, bicgstab).

/* EXPECT

True 7 True True
True True 3 2
True True True True True
True 3 True
True True True True True 4 True
True 7 True True True True True
True True True True True True
True True True True True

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
        NDArray<Double> A = <%sci [4, 1, 0; 1, 3, 1; 0, 1, 2] %>;
        NDArray<Double> b = <%sci [1, 2, 3] %>;

        Console.WriteLine(<%sci let S = sparse(A); norm(full(S) - A) < 1e-12 %> + " " + <%sci nnz(sparse(A)) %> + " " + <%sci let S = sparse(A); norm(S * [1, 1, 1] - [5, 5, 3]) < 1e-12 %>
                          + " " + <%sci let S = sparse(A); norm(S \ b - A \ b) < 1e-10 %>);
        Console.WriteLine(<%sci let S = sparse(A); norm(cg(S, b) - A \ b) < 1e-6 %> + " " + <%sci let S = sparse(A); let [x, n] = bicgstab(S, b); norm(x - A \ b) < 1e-6 && n > 0 %>
                          + " " + <%sci let S = sparse(A); S[1, 1] %> + " " + <%sci let S = sparse(A); S[end - 1, end - 1] %>);
        Console.WriteLine(<%sci let S = sparse(A); norm(full(S') - A') < 1e-12 %> + " " + <%sci let S = sparse(A); norm(full(S + S - 2 * S)) < 1e-12 %>
                          + " " + <%sci let S = sparse(A); norm(diag(S) - [4, 3, 2]) < 1e-12 %> + " " + <%sci let S = sparse(A); norm(full(-S) + A) < 1e-12 %>
                          + " " + <%sci norm(full(sparse([0, 1], [1, 0], [5, 6], 2, 2)) - [0, 5; 6, 0]) < 1e-12 %>);
        Console.WriteLine(<%sci norm(full(speye(3)) - eye(3)) < 1e-12 %> + " " + <%sci let S = sparse(A); rows(S) + cols(S) - 3 %> + " " + <%sci nnz(speye(3)) == 3 %>);

        // A row, a column and the parts (lists, ranges, masks) of a sparse matrix.
        Console.WriteLine(<%sci let S = sparse(A); norm(S[1, :] - [1, 3, 1]) < 1e-12 %> + " " + <%sci let S = sparse(A); norm(S[:, 2] - [0, 1, 2]) < 1e-12 %>
                          + " " + <%sci let S = sparse(A); norm(full(S[[0, 2], :]) - [4, 1, 0; 0, 1, 2]) < 1e-12 %>
                          + " " + <%sci let S = sparse(A); norm(full(S[0 .. 2, 1 .. 3]) - [1, 0; 3, 1]) < 1e-12 %>
                          + " " + <%sci let S = sparse(A); norm(full(S[diag(S) > 2.5, :]) - [4, 1, 0; 1, 3, 1]) < 1e-12 %>
                          + " " + <%sci let S = sparse(A); nnz(S[[0, 0], :]) %> + " " + <%sci let S = sparse(A); norm(S[end - 1, :] - [0, 1, 2]) < 1e-12 %>);

        // The complex sparse matrices: the same operators, the indexes and the functions.
        NDArray<Complex> Z = <%sci [4, 1i, 0; 1i, 3, 1; 0, 1, 2 + 1i] %>;
        NDArray<Complex> c = <%sci [1, 1i, 2 - 1i] %>;

        Console.WriteLine(<%sci let S = sparse(Z); norm(full(S) - Z) < 1e-12 %> + " " + <%sci nnz(sparse(Z)) %> + " " + <%sci let S = sparse(Z); norm(S * c - Z * c) < 1e-12 %>
                          + " " + <%sci let S = sparse(Z); norm(S \ c - Z \ c) < 1e-10 %> + " " + <%sci let S = sparse(Z); norm(full(S') - Z') < 1e-12 %>
                          + " " + <%sci let S = sparse(Z); norm(full(S.') - Z.') < 1e-12 %> + " " + <%sci let S = sparse(Z); norm(full(S + S - 2 * S)) < 1e-12 %>);
        Console.WriteLine(<%sci let S = sparse(Z); norm(full((1 + 1i) * S) - (1 + 1i) * Z) < 1e-12 %> + " " + <%sci let S = sparse(Z); norm(full(-S) + Z) < 1e-12 %>
                          + " " + <%sci let S = sparse(Z); abs(S[0, 1] - 1i) < 1e-12 %> + " " + <%sci let S = sparse(Z); norm(S[1, :] - [1i, 3, 1]) < 1e-12 %>
                          + " " + <%sci let S = sparse(Z); norm(full(S[[0, 2], 1 .. 3]) - [1i, 0; 1, 2 + 1i]) < 1e-12 %>
                          + " " + <%sci let S = sparse(Z); let [x, n] = bicgstab(S, c); norm(x - Z \ c) < 1e-6 %>);

        // A real matrix with a complex one, and the triplets.
        Console.WriteLine(<%sci let R = sparse(A); let S = sparse(Z); norm(full(R + S) - (A + Z)) < 1e-12 %> + " " + <%sci let R = sparse(A); norm(R * c - A * c) < 1e-12 %>
                          + " " + <%sci let R = sparse(A); norm(R \ c - A \ c) < 1e-10 %> + " " + <%sci let R = sparse(A); norm(full(1i * R) - 1i * A) < 1e-12 %>
                          + " " + <%sci norm(full(sparse([0, 1], [1, 0], [5i, 6], 2, 2)) - [0, 5i; 6, 0]) < 1e-12 %>);
    }
}
