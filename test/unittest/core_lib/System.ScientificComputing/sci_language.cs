// The language sci (<%sci ... %>, Language/Scientific.dialect): the values (numbers, vectors, matrices), the operators and their priorities, the indexes, the functions, the host.

/* EXPECT

[[4, 1],
[1, 3]]
[0.09090909090909091, 0.6363636363636364]
[[17, 7],
[7, 10]]
[[17, 2],
[2, 10]]
[[4, 1],
[1, 3]]
[0, 1, 2, 3, 4] [0, 2, 4]
-4 64 7 -6 2.5
[1, 2, 3, 4] [3, 4, 5]
1 [1, 3] [4, 1] [[1, 3]]
[[75, 38],
[38, 37]]
13.23606797749979 3 4 2
[0, 0.5, 1] [[1, 0],
[0, 1]] [[0, 0]]
12 8 6
hello 4
caught caught

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    static Double Twice(Double x) => x * 2.0;

    static Double Scale(Double x) => x + 100.0;

    static Boolean Fails(Func<Double> f)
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
        // The values, the operators of the matrices and of the items.
        NDArray<Double> A = <%sci [4, 1; 1, 3] %>;
        NDArray<Double> b = <%sci [1, 2] %>;
        Console.WriteLine(A);
        Console.WriteLine(<%sci A \ b %>);
        Console.WriteLine(<%sci A * A %>);
        Console.WriteLine(<%sci A .* A + 1 %>);
        Console.WriteLine(<%sci A' %>);
        Console.WriteLine(<%sci 0 .. 5 %> + " " + <%sci (0 .. 3) * 2 %>);

        // The priorities: the power is above the sign, the range is the last.
        Console.WriteLine(<%sci -2 ^ 2 %> + " " + <%sci 2 ^ 3 ^ 2 %> + " " + <%sci 1 + 2 * 3 %> + " " + <%sci 2 * (1 - 4) %> + " " + <%sci 10 / 4 %>);
        Console.WriteLine(<%sci 1 .. 3 + 2 %> + " " + <%sci (0 .. 3) + 3 %>);

        // The indexes: the first is 0, a part has not its end, : is all of a dimension.
        Console.WriteLine(<%sci A[0, 1] %> + " " + <%sci A[1, :] %> + " " + <%sci A[:, 0] %> + " " + <%sci A[1 .. 2, 0 .. 2] %>);
        Console.WriteLine(<%sci A ^ 3 %>);

        // The functions of the library, the constants, a comment.
        Console.WriteLine(<%sci det(A) + norm(b) # a comment
                          %> + " " + <%sci len(0 .. 3) %> + " " + <%sci rows(zeros(4, 2)) %> + " " + <%sci sum(1 .. 3) - 1 %>);
        Console.WriteLine(<%sci linspace(0, 1, 3) %> + " " + <%sci eye(2) %> + " " + <%sci zeros(1, 2) %>);

        // The host: its variables, its methods, and what is in the blocks.
        Double x = 5.0;
        Console.WriteLine(<%sci x + Twice(1) + 5 %> + " " + Twice(<%sci x + 3 %>) / 2.0 + " " + <%sci Scale(x) - 99 %>);
        String text = "hello";
        Console.WriteLine(text + " " + <%sci len(A[0, :]) + 2 %>);

        // The mistakes that are seen when it runs.
        Console.WriteLine((Fails(() => <%sci A[0, 5] %>)? "caught" : "no") + " " + (Fails(() => <%sci sum(A / A) %>)? "caught" : "no"));
    }
}
