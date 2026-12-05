// The language sci: a variable of the host that is named as a word of sci (let for in while if else break continue return fn, end) is written with a @, as in C#.

/* EXPECT

7 9
12 4
10 40
3 3
15
3
42 0
3
1.5

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    static Double @for(Double @in) { return @in * 3; }
    static Double sin(Double x) { return 42; }

    [EntryPoint]
    public static void Main()
    {
        Double @if = 3;
        Double @end = 7;
        Double @return = 9;
        Double @let = 4;
        NDArray<Double> v = <%sci [10, 20, 30, 40] %>;

        // A host variable that is a word of sci; `end` stays the size of the dimension.
        Console.WriteLine(<%sci @end %> + " " + <%sci @return %>);
        Console.WriteLine(<%sci @if * @let %> + " " + <%sci @let %>);

        // As an index, and next to the end of the dimension: v[@if - 3] is the first, v[end - 1] the last.
        Console.WriteLine(<%sci v[@if - 3] %> + " " + <%sci v[end - 1] %>);

        // A variable of the block, and an assignment to a host variable.
        Console.WriteLine(<%sci let @while = 2; @if = @while + 1; @if %> + " " + @if);

        // A function of the host, a loop with a variable of the host.
        Console.WriteLine(<%sci @for(5) %>);
        Console.WriteLine(<%sci let r = 0; for @in in 1 .. 3 { r += @in; } r %>);

        // @sin is the method of the host, sin the function of the library; the params of fn and of a lambda can be names of the host.
        Console.WriteLine(<%sci @sin(1) %> + " " + <%sci sin(0) %>);
        Console.WriteLine(<%sci fn g(@fn: num): num { return @fn + 1; } g(2) %>);
        Console.WriteLine(<%sci quad(@in => @in * 3, 0, 1) %>);
    }
}
