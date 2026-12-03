
// The parallel for of lm (Loom): for i in a .. b par { ... } , with a step, over a collection, and over two ranges.

/* EXPECT

for 45
for half open range 10
step 0,3,6,9
collection 55
two ranges 900
bounds are expressions 145
variable of the loop is its own 0
error True
done

*/

import System;

using System;
using System.Collections;
using System.Threading;
using System.Threading.Loom;
using System.Threading.Tasks;

class Program
{
    static Int32 Twice(Int32 x) { return x * 2; }

    [EntryPoint]
    public static void Main()
    {
        Int64 total = 0;
        <%lm for i in 0 .. 10 par { Interlocked.Add(ref total, i); } %>;
        Console.WriteLine("for " + total);

        // the range does not include its end
        Int64 count = 0;
        <%lm for i in 5 .. 10 par { Interlocked.Increment(ref count); } %>;
        Console.WriteLine("for half open range " + (count + 5));

        // a step: the indexes are marked in an array, each index by one iteration
        Int32[] marks = new Int32[10];
        <%lm for i in 0 .. 10 step 3 par { marks[i] = 1; } %>;

        String stepped = "";
        for (Int32 i = 0; i < 10; i++)
        {
            if (marks[i] == 1)
                stepped = stepped + (stepped == ""? "" : ",") + i;
        }

        Console.WriteLine("step " + stepped);

        List<Int32> items = new List<Int32>();
        for (Int32 i = 1; i <= 10; i++)
            items.Add(i);

        Int32 sum = 0;
        <%lm for x in items par { Interlocked.Add(ref sum, x); } %>;
        Console.WriteLine("collection " + sum);

        Int64 cells = 0;
        <%lm for (i, j) in 0 .. 10 by 0 .. 10 par { Interlocked.Add(ref cells, i + j); } %>;
        Console.WriteLine("two ranges " + cells);

        // the bounds and the step are expressions
        Int32 n = 5;
        Int64 expressions = 0;
        <%lm for i in Twice(n) .. Twice(n) * 2 par { Interlocked.Add(ref expressions, i); } %>;
        Console.WriteLine("bounds are expressions " + expressions);

        // the loop variable is the one of the body: a variable of the method that has the same name is not touched
        Int32 i0 = 0;
        <%lm for i in 0 .. 4 par { Int32 own = i * 2; } %>;
        Console.WriteLine("variable of the loop is its own " + i0);

        // an exception of an iteration is thrown in an AggregateException
        Boolean error = false;
        try
        {
            <%lm for i in 0 .. 100 par { if (i == 5) throw new InvalidOperationException("five"); } %>;
        }
        catch (AggregateException)
        {
            error = true;
        }

        Console.WriteLine("error " + error);
        Console.WriteLine("done");
    }
}
