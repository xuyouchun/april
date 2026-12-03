// Par (System.Threading.Loom): For, For with a state for each worker, ForEach, For2D, Do, Spawn/Join, Reduce, Scan, queries.

/* EXPECT

for 499500
step 249500
acc 499500
stop True
foreach 55
for2d 900
do 3
spawn 42
reduce 5050
scan 5050 True
query 285 4
sorted 1 2 3
error True
cancel True

*/

import System;

using System;
using System.Collections;
using System.Threading;
using System.Threading.Loom;
using System.Threading.Tasks;

class Program
{
    static Int64 __sum;
    static Int32 __hit;

    static Void Add(Int32 i) { Interlocked.Add(ref __sum, i); }

    static Void Hit() { Interlocked.Increment(ref __hit); }

    [EntryPoint]
    public static void Main()
    {
        Par.For(0, 1000, Add);
        Console.WriteLine("for " + __sum);

        __sum = 0;
        Par.For(0, 1000, 2, Add, null);
        Console.WriteLine("step " + __sum);

        // a state for each worker, merged at the end
        Int64 total = 0;
        Delegate<Int64> init = () => 0L;
        Delegate<Int64, Int32, Int64> body = (i, local) => local + i;
        Delegate<Void, Int64> merge = local => { total += local; };
        Par.For<Int64>(0, 1000, init, body, merge, null);
        Console.WriteLine("acc " + total);

        // stop
        Int32 ran = 0;
        Delegate<Void, Int32, LoomState> stopper = (i, state) =>
        {
            Interlocked.Increment(ref ran);
            if (i == 3) state.Stop();
        };
        LoomOptions one = new LoomOptions();
        one.Workers = 1;
        Par.For(0, 1000, stopper, one);
        Console.WriteLine("stop " + (ran < 1000));

        List<Int32> list = new List<Int32>();
        for (Int32 i = 1; i <= 10; i++)
            list.Add(i);
        Int32 items = 0;
        Par.ForEach<Int32>(list, x => { Interlocked.Add(ref items, x); });
        Console.WriteLine("foreach " + items);

        Int64 cells = 0;
        Par.For2D(0, 10, 0, 10, (i, j) => { Interlocked.Add(ref cells, i + j); }, null);
        Console.WriteLine("for2d " + cells);

        Par.Do(Hit, Hit, Hit);
        Console.WriteLine("do " + __hit);

        Task<Int32> t = Par.Spawn<Int32>(() => 42);
        Console.WriteLine("spawn " + Par.Join<Int32>(t));

        List<Int32> hundred = new List<Int32>();
        for (Int32 i = 1; i <= 100; i++)
            hundred.Add(i);
        Console.WriteLine("reduce " + Par.Reduce<Int32>(hundred, (a, b) => a + b, 0));

        Int32[] source = new Int32[100];
        for (Int32 i = 0; i < 100; i++)
            source[i] = i + 1;
        Int32[] scanned = Par.Scan<Int32>(source, (a, b) => a + b, 0, null);
        Boolean ok = true;
        for (Int32 i = 1; i < 100; i++)
            ok = ok && scanned[i] == scanned[i - 1] + source[i];
        Console.WriteLine("scan " + scanned[99] + " " + ok);

        List<Int32> ten = new List<Int32>();
        for (Int32 i = 0; i < 10; i++)
            ten.Add(i);
        Int32 squares = Par.From<Int32>(ten).Map<Int32>(x => x * x).Filter(x => x % 2 == 1 || x == 4).Sum();
        Console.WriteLine("query " + (Par.From<Int32>(ten).Map<Int32>(x => x * x).Sum()) + " " + Par.From<Int32>(ten).Filter(x => x > 5).Count);

        List<Int32> unsorted = new List<Int32>();
        unsorted.Add(3); unsorted.Add(1); unsorted.Add(2);
        Int32[] sorted = Par.From<Int32>(unsorted).SortBy<Int32>(x => x).ToArray();
        Console.WriteLine("sorted " + sorted[0] + " " + sorted[1] + " " + sorted[2]);

        Boolean error = false;
        try
        {
            Par.For(0, 100, i => { if (i == 5) throw new InvalidOperationException("five"); });
        }
        catch (AggregateException)
        {
            error = true;
        }
        Console.WriteLine("error " + error);

        CancellationTokenSource source2 = new CancellationTokenSource();
        source2.Cancel();
        LoomOptions cancelled = new LoomOptions();
        cancelled.Cancel = source2.Token;
        Boolean cancel = false;
        try
        {
            Par.For(0, 100, Add, cancelled);
        }
        catch (OperationCanceledException)
        {
            cancel = true;
        }
        Console.WriteLine("cancel " + cancel);
    }
}
