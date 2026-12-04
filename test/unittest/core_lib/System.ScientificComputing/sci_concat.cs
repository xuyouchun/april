// The literals of the language sci that have vectors and matrices in them: [a, b] puts side by side, [a; b] one under the other.

/* EXPECT

[1, 2, 3, 4, 5]
[1, 2, 3, 4, 5, 6]
[[1, 2, 5],
[3, 4, 6]]
[[1, 2, 7, 8],
[3, 4, 9, 10]]
[[1, 2],
[3, 4],
[5, 6]]
[[1, 2, 0],
[3, 4, 0],
[7, 8, 1]]
[[1, 2, 3],
[4, 5, 6]]
[1, 2, 3, 4]
[[1, 0],
[0, 1],
[2, 2]]
caught caught caught

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    static Boolean Fails(Func<NDArray<Double>> f)
    {
        try
        {
            f();
            return false;
        }
        catch (ArgumentException e)
        {
            return true;
        }
    }

    [EntryPoint]
    public static void Main()
    {
        NDArray<Double> A = <%sci [1, 2; 3, 4] %>;
        NDArray<Double> v = <%sci [1, 2] %>;
        NDArray<Double> c = <%sci [5, 6] %>;

        // Numbers and vectors: a vector.
        Console.WriteLine(<%sci [v, 3, [4, 5]] %>);
        Console.WriteLine(<%sci [v, 3 .. 7] %>);

        // A matrix, and a vector that is a column of it (it has as many items as the matrix has rows).
        Console.WriteLine(<%sci [A, c] %>);
        Console.WriteLine(<%sci [A, [7, 8; 9, 10]] %>);

        // One under the other: a vector is a row.
        Console.WriteLine(<%sci [A; c] %>);
        NDArray<Double> big = <%sci [A, [0; 0]; [7, 8], 1] %>;
        Console.WriteLine(big);

        // Vectors only: the rows.
        Console.WriteLine(<%sci [[1, 2, 3]; [4, 5, 6]] %>);
        Console.WriteLine(<%sci [v, v + 2] %>);
        Console.WriteLine(<%sci [eye(2); [2, 2]] %>);

        // The mistakes: the sizes.
        Console.WriteLine((Fails(() => <%sci [A, [1, 2, 3]] %>)? "caught" : "no") + " " + (Fails(() => <%sci [A; [1, 2, 3]] %>)? "caught" : "no") + " "
                            + (Fails(() => <%sci [A, eye(3)] %>)? "caught" : "no"));
    }
}
