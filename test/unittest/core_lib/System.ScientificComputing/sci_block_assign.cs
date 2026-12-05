// The language sci: the assignment to a block of a matrix, A[rows, columns] = x, where an index is a list, a range or a mask.

/* EXPECT

[[1, 0, 3],
[0, 5, 0],
[7, 8, 0]]
[[0, 0, 0],
[0, 0, 0],
[7, 8, -9]]
[[1, 9, 3],
[-4, 9, -6],
[7, 9, -9]]
[[10, -2, 20],
[-4, 5, -6],
[30, 8, 40]]
[[1, 100, 3],
[-4, 5, -6],
[7, 100, -9]]
[[1, -2, 3],
[-4, 5, -6],
[7, 8, 8]]
the index tells 4 items, and 3 are given

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    static NDArray<Double> Make() => <%sci [1, -2, 3; -4, 5, -6; 7, 8, -9] %>;

    [EntryPoint]
    public static void Main()
    {
        NDArray<Double> A = Make();
        <%sci A[A < 0] = 0; %>;
        Console.WriteLine(A);

        NDArray<Double> B = Make();
        <%sci B[[1, 0, 1], :] = 0; %>;
        Console.WriteLine(B);

        NDArray<Double> C = Make();
        <%sci C[:, C[0, :] < 0] = 9; %>;
        Console.WriteLine(C);

        // Rows and columns that are masks: the values go row by row.
        NDArray<Double> D = Make();
        <%sci D[D[:, 0] > 0, D[0, :] > 0] = [10, 20; 30, 40]; %>;
        Console.WriteLine(D);

        NDArray<Double> E = Make();
        <%sci E[E[:, 0] > 0, 1] = 100; %>;
        Console.WriteLine(E);

        NDArray<Double> F = Make();
        <%sci F[2, [2]] = F[2, 1]; %>;
        Console.WriteLine(F);

        try
        {
            NDArray<Double> G = Make();
            <%sci G[[0, 1], [0, 1]] = [1, 2, 3]; %>;
        }
        catch (ArgumentException e)
        {
            Console.WriteLine(e.Message);
        }
    }
}
