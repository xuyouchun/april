// The language sci: `end` after any value (a bracket, a call, another index), not only after a name; and the updates .*= ./= ^= .^= of a variable and of an item.

/* EXPECT

1
14 25
4 1
-11
1
[2, 4, 6]
[1, 2, 3]
[1, 4, 9]
9
[4, 4, 12]

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    static Int32 calls = 0;

    static NDArray<Double> Make()
    {
        calls++;
        return NDArray<Double>.FromArray(new Double[] { 10.0, 20.0, 30.0 }, 3);
    }

    [EntryPoint]
    public static void Main()
    {
        NDArray<Double> v = <%sci [5, -1, 3, -4, 0] %>;
        NDArray<Double> A = <%sci [1, 2; 3, 4] %>;

        // end of a value that is not a name: (v + 1)[end - 1] is the last of v + 1.
        Console.WriteLine(<%sci (v + 1)[end - 1] %>);
        Console.WriteLine(<%sci (A * A)[end - 1, 0] - 1 %> + " " + <%sci (A .* A)[end - 1, end - 1] + 9 %>);

        // A chain of indexes: each one has its own end.
        Console.WriteLine(<%sci A[end - 1, :][end - 1] %> + " " + <%sci A[:, 0][end - 2] %>);

        // The value is computed once, though end needs its size.
        Console.WriteLine(<%sci Make()[end - 1] / 15 - 13 %>);
        Console.WriteLine(calls);

        // .*= ./= ^= .^= of a variable of the host, and of an item.
        NDArray<Double> w = <%sci [1, 2, 3] %>;
        <%sci w .*= 2; %>;
        Console.WriteLine(w);
        <%sci w ./= 2; %>;
        Console.WriteLine(w);
        <%sci w .^= 2; %>;
        Console.WriteLine(w);

        Double d = 3.0;
        <%sci d ^= 2; %>;
        Console.WriteLine(d);

        NDArray<Double> u = <%sci [1, 2, 3] %>;
        <%sci u[end - 1] .*= 2; u .*= 2; u[0] ^= 2; u[end - 1] ./= 1; %>;
        Console.WriteLine(u);
    }
}
