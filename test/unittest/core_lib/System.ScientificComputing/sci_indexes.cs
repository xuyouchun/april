// The indexes of the language sci on any value (a call, a bracket, a vector, another index), and `end`: the size of the dimension.

/* EXPECT

3 4 3
2 7
[3, 4]
[2, 3, 4]
[3, 4]
4 3
[[1, 2],
[3, 9]]
[[1, 2],
[3, 9]]
[1, 2] 6
5

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    static NDArray<Double> Make() => NDArray<Double>.FromArray(new Double[] { 10.0, 20.0, 30.0 }, 3);

    [EntryPoint]
    public static void Main()
    {
        NDArray<Double> A = <%sci [1, 2; 3, 4] %>;
        NDArray<Double> v = <%sci [1, 2, 3, 4] %>;

        // Any value can be indexed.
        Console.WriteLine(<%sci (A * A)[0, 0] %> - 4 + " " + <%sci [1, 2, 3, 4][3] %> + " " + <%sci A[1, :][0] %>);
        Console.WriteLine(<%sci Make()[1] / 10 %> + " " + <%sci (v + 3)[3] %>);

        // end: the size of the dimension of the array (it is written twice, so it is a name).
        Console.WriteLine(<%sci v[end - 2 .. end] %>);
        Console.WriteLine(<%sci v[1 .. end] %>);
        Console.WriteLine(<%sci A[end - 1, :] %>);
        Console.WriteLine(<%sci A[end - 1, end - 1] %> + " " + <%sci v[end - 1] - 1 %>);

        // end in the statements.
        <%sci A[end - 1, end - 1] = 9; %>;
        Console.WriteLine(A);
        <%sci A[end - 1, end - 1] += 0; %>;
        Console.WriteLine(A);
        Console.WriteLine(<%sci A[0, :] %> + " " + <%sci sum(v[end - 2 .. end]) - 1 %>);
        Console.WriteLine(<%sci let w = [5, 6, 7]; w[end - 3] %>);
    }
}
