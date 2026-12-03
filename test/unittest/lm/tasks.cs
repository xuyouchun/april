
// The tasks of lm (Loom): par { a; b; c } (the branches run together), spawn and join.

/* EXPECT

branches 1 2 3
block branch 5
spawn value 42
spawn call 84
spawn block done
join twice 42 42
done

*/

import System;

using System;
using System.Threading;
using System.Threading.Loom;
using System.Threading.Tasks;

class Program
{
    static Int32 Twice(Int32 x) { return x * 2; }

    [EntryPoint]
    public static void Main()
    {
        Int32 a = 0, b = 0, c = 0;
        <%lm par { a = 1; b = 2; c = 3; } %>;
        Console.WriteLine("branches " + a + " " + b + " " + c);

        // a block is one branch: its statements run one after the other
        Int32 d = 0, e = 0;
        <%lm par { { d = 2; d = d + 3; } e = 1; } %>;
        Console.WriteLine("block branch " + d);

        Task<Int32> value = <%lm spawn 42 %>;
        Console.WriteLine("spawn value " + <%lm join value %>);

        Task<Int32> call = <%lm spawn Twice(42) %>;
        Console.WriteLine("spawn call " + <%lm join call %>);

        // a block gives no value: it is a Task
        Int32 flag = 0;
        Task work = <%lm spawn { Interlocked.Increment(ref flag); } %>;
        Par.Wait(work);
        Console.WriteLine("spawn block " + (flag == 1? "done" : "not done"));

        // a task can be joined twice
        Console.WriteLine("join twice " + <%lm join value %> + " " + <%lm join value %>);
        Console.WriteLine("done");
    }
}
