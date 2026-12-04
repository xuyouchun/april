// The functions and the return of the language sci: fn, params and results of the types num and array, a function that calls itself, one that changes the variables of
// the block and of the host, return in a function and in a block.

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    static Double Twice(Double x) => x * 2.0;

    [EntryPoint]
    public static void Main()
    {
        // A function: the params and the result are numbers when they are not told. It can call itself.
        Double f5 = <%sci fn fact(n) { if n < 2 { return 1; } return n * fact(n - 1); } fact(5) %>;
        Console.WriteLine(f5);
        Console.WriteLine(<%sci fn fib(n) { if n < 2 { return n; } return fib(n - 1) + fib(n - 2); } fib(15) %>);

        // The arrays: `: array` for a param and for the result.
        NDArray<Double> A = <%sci [1, 2; 3, 4] %>;
        NDArray<Double> B = <%sci fn scale(M: array, k): array { return M * k; } scale(A, 3) + 1 %>;
        Console.WriteLine(B);
        Console.WriteLine(<%sci fn trace2(M: array) { return M[0, 0] + M[1, 1]; } trace2(A' * A) %>);

        // Functions call functions, and use the variables that were told before them, and the methods of the host.
        Console.WriteLine(<%sci let k = 10; fn plus(x) { return x + k; } fn twice(x) { return plus(plus(x)); } twice(1) + Twice(1) %>);

        // A function without a result changes the variables of the block, or of the host.
        Double total = 0.0;
        <%sci fn add(x): void { total += x; } for i in 0 .. 4 { add(i); } %>;
        Console.WriteLine(total);

        // `return` in a loop of a function; a function that has a loop with break.
        Console.WriteLine(<%sci fn first_above(v: array, limit) { for x in v { if x > limit { return x; } } return -1; } first_above(0 .. 10, 6.5) + first_above(0 .. 3, 9) %>);
        Console.WriteLine(<%sci fn count(n) { let c = 0; while 1 == 1 { c += 1; if c >= n { break; } } return c; } count(4) %>);

        // A function that is declared in a loop.
        Double acc = 0.0;
        <%sci for i in 1 .. 4 { fn sq(x) { return x * x; } acc += sq(i); } %>;
        Console.WriteLine(acc);

        // return in a block is its value: the rest of the statements is not run.
        Double v = <%sci let t = 10; if t > 5 { return t * 2; } t %>;
        Console.WriteLine(v);
        <%sci fn show(x): void { print(x); return; } show(A[0, 1]); %>;
    }
}

/* EXPECT

120
610
[[4, 7],
[10, 13]]
30
23
6
6
4
14
20
2

*/
