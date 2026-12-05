// The language sci: logical indexes. A comparison (and & | !) gives a logical array; as an index it tells the items that are taken: v[v > 2], A[A > 0], and the
// statements v[v < 0] = 0.

/* EXPECT

[5, 3]
[-1]
[5, 3] 2
[5, 0, 3, 0, 0]
[10, 0, 20, 0, 0]
[1, 4]
[[1, 0],
[0, 4]]
[[1, -2]]
[5, -1, -4, 0]
[5, 3] [-1, 5, -1]
True 1
the mask has 2 items, and 5 are needed
9.23606797749979 2 2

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
        NDArray<Double> v = <%sci [5, -1, 3, -4, 0] %>;

        Console.WriteLine(<%sci v[v > 2] %>);
        Console.WriteLine(<%sci v[(v < 0) & (v > -3)] %>);

        // A mask is a value: it is kept in a variable.
        Console.WriteLine(<%sci let m = v > 0; v[m] %> + " " + <%sci sum(v > 0) %>);

        // The assignments: a number for all the items, or a vector of values (one for each).
        NDArray<Double> w = <%sci [5, -1, 3, -4, 0] %>;
        <%sci w[w < 0] = 0; %>;
        Console.WriteLine(w);

        <%sci w[w > 2] = [10, 20]; %>;
        Console.WriteLine(w);

        // A matrix: the mask has its shape (the items are taken by rows), and a mask of the rows or of the columns.
        NDArray<Double> A = <%sci [1, -2; -3, 4] %>;
        Console.WriteLine(<%sci A[A > 0] %>);

        <%sci A[A < 0] = 0; %>;
        Console.WriteLine(A);

        NDArray<Double> B = <%sci [1, -2; -3, 4] %>;
        Console.WriteLine(<%sci B[B[:, 0] > 0, :] %>);

        // ! and |.
        Console.WriteLine(<%sci v[!(v > 0) | (v == 5)] %>);

        // The numbers are places, a mask is not (it is the result of a comparison).
        Console.WriteLine(<%sci v[[0, 2]] %> + " " + <%sci v[[1, 0, 1]] %>);

        // The values that are made from a mask are not masks.
        Console.WriteLine(<%sci any(v > 4) %> + " " + <%sci sum(v > 4) %>);

        // A mask of a wrong size.
        try
        {
            NDArray<Double> small = <%sci [1, 2] > 1 %>;
            Console.WriteLine(<%sci v[small] %>);
        }
        catch (ArgumentException e)
        {
            Console.WriteLine(e.Message);
        }

        // The complex arrays are indexed by a mask of reals too.
        NDArray<Complex> z = <%sci [1 + 2i, -3, 5i, 7] %>;
        Console.WriteLine(<%sci sum(abs(z[real(z) > 0])) %> + " " + <%sci len(z[real(z) > 0]) %> + " " + <%sci len(z[imag(z) != 0]) %>);
    }
}
