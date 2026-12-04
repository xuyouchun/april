// The language sci: the comparisons of arrays (an array of 1 and 0), & | ! of them, and any, all, find, isequal.

/* EXPECT

[0, 0, 1, 1, 1]
[1, 1, 0, 0, 0]
[1, 1, 0, 0, 0]
[[1, 1],
[1, 1]]
[0, 0, 1, 1, 0]
[0, 1, 1, 1, 1]
[1, 0, 0, 0, 0]
True False True False
True False
[2, 3, 4]
[3, 4, 5]
True False
2
caught caught
9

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
        NDArray<Double> v = <%sci [1, 2, 3, 4, 5] %>;
        NDArray<Double> A = <%sci [1, 2; 3, 4] %>;

        // With a number, on either side; with an array of the same shape.
        Console.WriteLine(<%sci v > 2 %>);
        Console.WriteLine(<%sci 3 > v %>);
        Console.WriteLine(<%sci v == [1, 2, 3, 4, 5] & v < 3 | [0, 1, 0, 0, 0] %>);
        Console.WriteLine(<%sci A >= 2 | A == 1 %>);

        // & binds tighter than |, and the comparison tighter than both; ! turns 1 and 0.
        Console.WriteLine(<%sci v > 2 & v < 5 %>);
        Console.WriteLine(<%sci v > 1 | v == 1 & v < 0 %>);
        Console.WriteLine(<%sci !(v > 1) %>);

        // any, all, isequal.
        Console.WriteLine(<%sci any(v > 4) %> + " " + <%sci all(v > 4) %> + " " + <%sci all(v > 0) %> + " " + <%sci any(v > 5) %>);
        Console.WriteLine(<%sci isequal(v, v + 0) %> + " " + <%sci isequal(v, [1, 2, 3, 4, 6]) %>);

        // find, and an index that is an array of places: the items that are asked for.
        Console.WriteLine(<%sci find(v > 2) %>);
        Console.WriteLine(<%sci v[find(v > 2)] %>);

        // Numbers: the Boolean, as before (if, while, && and ||).
        Console.WriteLine(<%sci 1 < 2 && 2 <= 2 %> + " " + <%sci 3 != 3 || !(1 == 1) %>);

        Console.WriteLine(<%sci let s = 0; for k in 0 .. 5 { if v[k] > 1 && v[k] < 4 { s += 1; } } s %>);

        // The mistakes: the shapes.
        Console.WriteLine((Fails(() => <%sci v > [1, 2] %>)? "caught" : "no") + " " + (Fails(() => <%sci v & A %>)? "caught" : "no"));

        // A mask of a block.
        Console.WriteLine(<%sci let m = v > 1 & v < 5; sum(v[find(m)]) %>);
    }
}
