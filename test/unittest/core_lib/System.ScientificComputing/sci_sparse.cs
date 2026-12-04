// The language sci: sparse matrices (sparse, speye, full, nnz, S * x, S \ b, cg, bicgstab).

/* EXPECT

True 7 True True
True True 3 2
True True True True True
True 3 True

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
    }
}
