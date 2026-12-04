// The flag form of sci (``sci code): the code is an expression, so a `;` after it is the `;` of the statement of the host.

/* EXPECT

[0, 1, 2, 3, 4]
3
[2, 4, 6]
2
10
7 [5, 6]
-3
[2, 4]

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    static NDArray<Double> Twice(NDArray<Double> a)
    {
        return ``sci a * 2;
    }

    [EntryPoint]
    public static void Main()
    {
        // The code ends at the `)`.
        Console.WriteLine(``sci 0 .. 5);

        // The code ends before the `;`, that is the one of the statement.
        Double d = ``sci 1 + 2;
        Console.WriteLine(d);
        NDArray<Double> v = ``science [1, 2, 3] * 2;
        Console.WriteLine(v);

        Double s = 2.0;
        Console.WriteLine(``sci s);
        Double e = ``sci sum(0 .. 5);
        Console.WriteLine(e);

        // More than one in an expression of the host.
        Console.WriteLine((``sci 3 + 4) + " " + (``sci [5, 6]));
        Double n = -``sci 3;
        Console.WriteLine(n);

        // A statement that returns it.
        Console.WriteLine(Twice(``sci [1, 2]));
    }
}
