// The statements of the language sci: let, assignments (of a variable of the block, of the host, of an item), for, while, if, and the value of a block.

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    static Double Twice(Double x) => x * 2.0;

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
        // The statements change the variables of the host.
        Double s = 0.0;
        <%sci for k in 0 .. 5 { s += k; } %>;
        Console.WriteLine(s);

        // `let` makes a variable of the block; the last expression is the value of the block.
        Double t = <%sci let a = 2; let b = a * 3; b + 1 %>;
        Console.WriteLine(t);
        Console.WriteLine(<%sci let v = 0 .. 4; sum(v .* v) %>);

        // A block that is only an expression is the expression: its type is the type of the expression.
        NDArray<Double> w = <%sci let x = [1, 2, 3]; x * 2 %>;
        Console.WriteLine(w);

        // The items: A[i, j] = x, A[i, :] = row, A[:, j] = column, a number for all.
        NDArray<Double> A = <%sci zeros(2, 3) %>;
        <%sci A[0, 1] = 5; A[1, :] = [7, 8, 9]; A[:, 0] = [1, 2]; %>;
        Console.WriteLine(A);
        <%sci A[0, :] = 4; A[1, 2] += 1; %>;
        Console.WriteLine(A);

        // The loops and the conditions.
        Double n = 1.0;
        <%sci while n < 100 { n *= 3; } %>;
        Console.WriteLine(n);

        Double r = 0.0;
        <%sci if n > 500 || n < 0 { r = 1; } else if n > 10 && !(n == 243) { r = 2; } else if n == 243 { r = 3; } else { r = 4; } %>;
        Console.WriteLine(r);

        // The sum of the items of a matrix, by two loops.
        NDArray<Double> M = <%sci [1, 2; 3, 4] %>;
        Double total = 0.0;
        <%sci for i in 0 .. rows(M) { for j in 0 .. cols(M) { total += M[i, j] * (i + 1); } } %>;
        Console.WriteLine(total);
        <%sci for x in M { total -= x; } %>;
        Console.WriteLine(total);

        // break and continue: the first even number that is above 6 (the odd ones are skipped), the sum that stops at 10.
        Double first = 0.0;
        <%sci for k in 0 .. 100 { if k - 2 * floor(k / 2) == 1 { continue; } if k > 6 { first = k; break; } } %>;
        Console.WriteLine(first);
        Double acc = 0.0;
        Double w2 = 0.0;
        <%sci while 1 == 1 { w2 += 1; if w2 > 8 { break; } if w2 < 3 { continue; } acc += w2; } %>;
        Console.WriteLine(acc + " " + w2);
        // break leaves the inner loop only.
        Double pairs = 0.0;
        <%sci for i in 0 .. 4 { for j in 0 .. 4 { if j > i { break; } pairs += 1; } } %>;
        Console.WriteLine(pairs);

        // The methods of the host, and print.
        Double h = <%sci let q = Twice(4); q - 1 %>;
        Console.WriteLine(h);
        <%sci print(h + 1); print(M'); %>;

        // The host variable is changed by the update operators.
        Double u = 10.0;
        <%sci u -= 4; u /= 2; u *= 5; %>;
        Console.WriteLine(u);

        // The mistakes that are seen when it runs.
        NDArray<Double> B = <%sci zeros(2, 2) %>;
        Console.WriteLine((Fails(() => { <%sci B[0, 5] = 1; %>; return 0.0; })? "caught" : "no"));
    }
}

/* EXPECT

10
7
14
[2, 4, 6]
[[1, 5, 0],
[2, 8, 9]]
[[4, 4, 4],
[2, 8, 10]]
243
3
17
7
8
33 9
10
7
8
[[1, 3],
[2, 4]]
15
caught

*/
