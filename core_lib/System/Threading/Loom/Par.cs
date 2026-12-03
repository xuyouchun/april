/*
 *  System.dll
 *
 *  Par: the calls that the constructs of the language Loom are translated until (see docs/loom-design.md). It is built on
 *  System.Threading.Tasks.Parallel, the tasks and the threads.
 */

namespace Threading.Loom;

using Collections;
using Threading.Tasks;

////////// ////////// ////////// ////////// //////////

// What a loop with a state body can do: stop the loop (the iterations that began end, the others do not begin).
public sealed class LoomState
{
    private Boolean __stopped;

    public Boolean IsStopped
    {
        get
        {
            lock (this)
                return __stopped;
        }
    }

    public Void Stop()
    {
        lock (this)
            __stopped = true;
    }
}

public static class Par
{
    // Counts the loops that the running thread is in: a loop that is in another runs in the thread that has it (LoomOptions.NestedInline).
    [ThreadStatic] private static Int32 __depth;

    internal static Void Enter()
    {
        __depth = __depth + 1;
    }

    internal static Void Leave()
    {
        __depth = __depth - 1;
    }

    // Whether the work of `count` items runs in the thread that calls.
    internal static Boolean Sequential(LoomOptions options, Int32 count)
    {
        if (count <= 1 || options.WorkerCount() <= 1)
            return true;

        return options.NestedInline && __depth > 0;
    }

    // The iterations of a chunk.
    internal static Int32 ChunkSize(LoomOptions options, Int32 count)
    {
        if (options.Chunk > 0)
            return options.Chunk;

        // The chunks of a deterministic reduction do not depend on the machine.
        if (options.Deterministic)
            return 1024;

        Int32 workers = options.WorkerCount();

        if (options.Schedule == LoomSchedule.Static)
            return (count + workers - 1) / workers;

        Int32 size = count / (workers * 8);
        return size < 1? 1 : size;
    }

    internal static Int32 ChunkCount(Int32 count, Int32 size)
    {
        return (count + size - 1) / size;
    }

    ////////// ////////// ////////// ////////// //////////
    // Loops

    // body(i) for the indexes from `from` to `to` (not included), in the pool. The loop ends when all the iterations did; an exception
    // stops it (the iterations that began end) and is thrown in an AggregateException.
    public static Void For(Int32 begin, Int32 until, Delegate<Void, Int32> body)
    {
        For(begin, until, body, null);
    }

    public static Void For(Int32 begin, Int32 until, Delegate<Void, Int32> body, LoomOptions options)
    {
        LoomOptions o = LoomOptions.Of(options);
        o.Cancel.ThrowIfCancellationRequested();

        Int32 count = until - begin;
        if (count <= 0)
            return;

        if (Sequential(o, count))
        {
            for (Int32 i = begin; i < until; i++)
            {
                o.Cancel.ThrowIfCancellationRequested();
                body(i);
            }

            return;
        }

        Int32 size = ChunkSize(o, count);
        ForChunks state = new ForChunks(begin, until, size, body);
        Delegate<Void, Int32> run = state.Run;

        Parallel.For(0, ChunkCount(count, size), o.ToParallel(), run);
    }

    // The same, with a step (it is more than 0).
    public static Void For(Int32 begin, Int32 until, Int32 step, Delegate<Void, Int32> body)
    {
        For(begin, until, step, body, null);
    }

    public static Void For(Int32 begin, Int32 until, Int32 step, Delegate<Void, Int32> body, LoomOptions options)
    {
        if (step <= 0)
            throw new ArgumentException("the step is more than 0");

        if (step == 1)
        {
            For(begin, until, body, options);
            return;
        }

        Int32 count = until <= begin? 0 : (until - begin + step - 1) / step;
        StepBody stepped = new StepBody(begin, step, body);
        Delegate<Void, Int32> run = stepped.Run;

        For(0, count, run, options);
    }

    // The body can stop the loop: state.Stop().
    public static Void For(Int32 begin, Int32 until, Delegate<Void, Int32, LoomState> body, LoomOptions options)
    {
        LoomOptions o = LoomOptions.Of(options);
        o.Cancel.ThrowIfCancellationRequested();

        Int32 count = until - begin;
        if (count <= 0)
            return;

        LoomState state = new LoomState();

        if (Sequential(o, count))
        {
            for (Int32 i = begin; i < until && !state.IsStopped; i++)
            {
                o.Cancel.ThrowIfCancellationRequested();
                body(i, state);
            }

            return;
        }

        Int32 size = ChunkSize(o, count);
        ForStateChunks chunks = new ForStateChunks(begin, until, size, body, state);
        Delegate<Void, Int32, ParallelLoopState> run = chunks.Run;

        Parallel.For(0, ChunkCount(count, size), o.ToParallel(), run);
    }

    // A loop whose workers have a state each: init() makes it (the accumulators of the language), body(i, local) returns the new one,
    // and merge(local) is called when a worker ends (the calls of merge do not overlap).
    public static Void For<L>(Int32 begin, Int32 until, Delegate<L> init, Delegate<L, Int32, L> body, Delegate<Void, L> merge,
                              LoomOptions options)
    {
        LoomOptions o = LoomOptions.Of(options);
        o.Cancel.ThrowIfCancellationRequested();

        Int32 count = until - begin;
        if (count <= 0)
            return;

        if (Sequential(o, count))
        {
            L local = init();

            for (Int32 i = begin; i < until; i++)
            {
                o.Cancel.ThrowIfCancellationRequested();
                local = body(i, local);
            }

            merge(local);
            return;
        }

        Int32 size = ChunkSize(o, count);
        ForLocalChunks<L> state = new ForLocalChunks<L>(begin, until, size, body, merge);

        Delegate<L, Int32, ParallelLoopState, L> run = state.Run;
        Delegate<Void, L> finish = state.Finish;

        Parallel.For<L>(0, ChunkCount(count, size), o.ToParallel(), init, run, finish);
    }

    // body(item) for each item of the source.
    public static Void ForEach<T>(IEnumerable<T> source, Delegate<Void, T> body)
    {
        ForEach<T>(source, body, null);
    }

    public static Void ForEach<T>(IEnumerable<T> source, Delegate<Void, T> body, LoomOptions options)
    {
        LoomOptions o = LoomOptions.Of(options);
        List<T> items = Items<T>(source);

        // The calls are in the order of the input.
        if (o.Ordered)
        {
            for (Int32 i = 0; i < items.Count; i++)
            {
                o.Cancel.ThrowIfCancellationRequested();
                body(items[i]);
            }

            return;
        }

        ForEachBody<T> each = new ForEachBody<T>(items, body);
        Delegate<Void, Int32> run = each.Run;

        For(0, items.Count, run, o);
    }

    // body(i, j) for the indexes of two ranges ([from1, to1) and [from2, to2)): the work is shared by the rows.
    public static Void For2D(Int32 from1, Int32 to1, Int32 from2, Int32 to2, Delegate<Void, Int32, Int32> body)
    {
        For2D(from1, to1, from2, to2, body, null);
    }

    public static Void For2D(Int32 from1, Int32 to1, Int32 from2, Int32 to2, Delegate<Void, Int32, Int32> body, LoomOptions options)
    {
        if (to2 <= from2)
            return;

        Rows2D rows = new Rows2D(from2, to2, body);
        Delegate<Void, Int32> run = rows.Run;

        For(from1, to1, run, options);
    }

    internal static List<T> Items<T>(IEnumerable<T> source)
    {
        List<T> items = new List<T>();
        IEnumerator<T> enumerator = source.GetEnumerator();

        while (enumerator.MoveNext())
            items.Add(enumerator.Current);

        return items;
    }

    ////////// ////////// ////////// ////////// //////////
    // Tasks

    // The branches run at the same time, and the call ends when all of them did (fork and join).
    public static Void Do(Delegate<Void>[] branches, LoomOptions options)
    {
        LoomOptions o = LoomOptions.Of(options);
        o.Cancel.ThrowIfCancellationRequested();

        InvokeBranches state = new InvokeBranches(branches);
        Delegate<Void, Int32> run = state.Run;

        if (Sequential(o, branches.Length))
        {
            for (Int32 i = 0; i < branches.Length; i++)
                run(i);

            return;
        }

        Parallel.For(0, branches.Length, o.ToParallel(), run);
    }

    public static Void Do(Delegate<Void> a, Delegate<Void> b)
    {
        Delegate<Void>[] branches = new Delegate<Void>[2];
        branches[0] = a;
        branches[1] = b;

        Do(branches, null);
    }

    public static Void Do(Delegate<Void> a, Delegate<Void> b, Delegate<Void> c)
    {
        Delegate<Void>[] branches = new Delegate<Void>[3];
        branches[0] = a;
        branches[1] = b;
        branches[2] = c;

        Do(branches, null);
    }

    public static Void Do(Delegate<Void> a, Delegate<Void> b, Delegate<Void> c, Delegate<Void> d)
    {
        Delegate<Void>[] branches = new Delegate<Void>[4];
        branches[0] = a;
        branches[1] = b;
        branches[2] = c;
        branches[3] = d;

        Do(branches, null);
    }

    // Starts the work that gives no value and returns at once. It is not a Spawn that takes a Delegate<Void>: a lambda that
    // has a call as its body (() => F()) fits a Delegate<Void> and a Delegate<T> both, and Spawn(() => F()) would be the one
    // of the void.
    public static Task Start(Delegate<Void> body)
    {
        return Start(body, null);
    }

    public static Task Start(Delegate<Void> body, LoomOptions options)
    {
        return Task.Run(body, LoomOptions.Of(options).Cancel);
    }

    // Starts the work that gives a value and returns at once.
    public static Task<T> Spawn<T>(Delegate<T> body)
    {
        return Spawn<T>(body, null);
    }

    public static Task<T> Spawn<T>(Delegate<T> body, LoomOptions options)
    {
        return Task.Run<T>(body, LoomOptions.Of(options).Cancel);
    }

    // Waits for the task that gives no value; the exception that it threw is thrown. It is not a Join: Join(task) of a Task<T> would
    // be this one (a conversion to the base) and not Join<T>.
    public static Void Wait(Task task)
    {
        task.Wait();
    }

    // Waits for the task, and gives its value; the exception that it threw is thrown.
    public static T Join<T>(Task<T> task)
    {
        return task.Result;
    }

    public static Void JoinAll(Array<Task> tasks)
    {
        Task.WaitAll(tasks);
    }

    // The index of the first task that ended.
    public static Int32 JoinAny(Array<Task> tasks)
    {
        return Task.WaitAny(tasks);
    }

    ////////// ////////// ////////// ////////// //////////
    // Reduction and scan

    // op(...op(op(identity, x0), x1)..., xn): the op has to be associative (the parts are combined in the order of the input, so it
    // does not have to commute); identity is the result of an empty source.
    public static T Reduce<T>(IEnumerable<T> source, Delegate<T, T, T> op, T identity)
    {
        return Reduce<T>(source, op, identity, null);
    }

    public static T Reduce<T>(IEnumerable<T> source, Delegate<T, T, T> op, T identity, LoomOptions options)
    {
        LoomOptions o = LoomOptions.Of(options);
        o.Cancel.ThrowIfCancellationRequested();

        List<T> items = Items<T>(source);
        Int32 count = items.Count;
        T result = identity;

        if (count == 0)
            return result;

        if (Sequential(o, count) && !o.Deterministic)
        {
            for (Int32 i = 0; i < count; i++)
                result = op(result, items[i]);

            return result;
        }

        // The parts are the same ones whatever the workers are, when the reduction is deterministic.
        Int32 size = ChunkSize(o, count);
        Int32 parts = ChunkCount(count, size);
        T[] partial = new T[parts];

        ReduceParts<T> state = new ReduceParts<T>(items, size, op, identity, partial);
        Delegate<Void, Int32> run = state.Run;

        if (Sequential(o, parts))
        {
            for (Int32 c = 0; c < parts; c++)
                run(c);
        }
        else
        {
            Parallel.For(0, parts, o.ToParallel(), run);
        }

        for (Int32 c = 0; c < parts; c++)
            result = op(result, partial[c]);

        return result;
    }

    // The inclusive scan: result[i] is op(...op(identity, x0)..., xi), a new array.
    public static T[] Scan<T>(T[] source, Delegate<T, T, T> op, T identity, LoomOptions options)
    {
        LoomOptions o = LoomOptions.Of(options);
        o.Cancel.ThrowIfCancellationRequested();

        Int32 count = source.Length;
        T[] result = new T[count];

        if (count == 0)
            return result;

        Int32 size = Sequential(o, count)? count : ChunkSize(o, count);
        Int32 parts = ChunkCount(count, size);
        T[] totals = new T[parts];

        ScanParts<T> state = new ScanParts<T>(source, result, size, op, identity, totals);
        Delegate<Void, Int32> scan = state.Scan;

        if (parts == 1)
        {
            scan(0);
            return result;
        }

        Parallel.For(0, parts, o.ToParallel(), scan);

        // The totals of the parts that are before each part.
        T carry = identity;
        for (Int32 c = 0; c < parts; c++)
        {
            T total = totals[c];
            totals[c] = carry;
            carry = op(carry, total);
        }

        Delegate<Void, Int32> add = state.Add;
        Parallel.For(1, parts, o.ToParallel(), add);

        return result;
    }

    ////////// ////////// ////////// ////////// //////////
    // Kernels

    // block(from, to) for the chunks of [0, n): the loop over the elements of a chunk is in the block.
    public static Void Kernel1D(Int32 n, Delegate<Void, Int32, Int32> block, LoomOptions options)
    {
        LoomOptions o = LoomOptions.Of(options);
        o.Cancel.ThrowIfCancellationRequested();

        if (n <= 0)
            return;

        if (Sequential(o, n))
        {
            block(0, n);
            return;
        }

        Int32 size = ChunkSize(o, n);
        KernelChunks state = new KernelChunks(n, size, block);
        Delegate<Void, Int32> run = state.Run;

        Parallel.For(0, ChunkCount(n, size), o.ToParallel(), run);
    }

    // block(rowFrom, rowTo, columnFrom, columnTo) for tiles of the rows (a tile has all the columns).
    public static Void Kernel2D(Int32 rows, Int32 columns, Delegate<Void, Int32, Int32, Int32, Int32> block, LoomOptions options)
    {
        if (rows <= 0 || columns <= 0)
            return;

        Tiles2D tiles = new Tiles2D(columns, block);
        Delegate<Void, Int32, Int32> run = tiles.Run;

        Kernel1D(rows, run, options);
    }

    ////////// ////////// ////////// ////////// //////////
    // Teams

    // `workers` threads run the body at the same time (each has its own TeamContext); the call ends when all of them did. The
    // workers are threads of their own (a barrier needs all of them to be running).
    public static Void Team(Int32 workers, Delegate<Void, TeamContext> body, LoomOptions options)
    {
        if (workers <= 0)
            throw new ArgumentException("a team has one worker or more");

        LoomOptions o = LoomOptions.Of(options);
        o.Cancel.ThrowIfCancellationRequested();

        TeamRun run = new TeamRun(workers, body, o.Cancel);
        Thread[] threads = new Thread[workers - 1];

        for (Int32 k = 1; k < workers; k++)
        {
            TeamWorker worker = new TeamWorker(run, k);
            Delegate<Void> work = worker.Work;

            threads[k - 1] = new Thread(work);
            threads[k - 1].Start();
        }

        TeamWorker first = new TeamWorker(run, 0);
        first.Work();

        for (Int32 k = 0; k < threads.Length; k++)
            threads[k].Join();

        run.Barrier.Dispose();

        if (run.Errors.Count > 0)
            throw new AggregateException(run.Errors.ToArray());
    }

    ////////// ////////// ////////// ////////// //////////
    // Queries

    // The start of a query: par xs | map ...
    public static LoomQuery<T> From<T>(IEnumerable<T> source)
    {
        return From<T>(source, null);
    }

    public static LoomQuery<T> From<T>(IEnumerable<T> source, LoomOptions options)
    {
        return new LoomQuery<T>(Items<T>(source), LoomOptions.Of(options));
    }
}

////////// ////////// ////////// ////////// //////////
// The state of the constructs above (a delegate is made of a method of an object).

internal sealed class ForChunks
{
    private Int32 __from;
    private Int32 __to;
    private Int32 __size;
    private Delegate<Void, Int32> __body;

    internal ForChunks(Int32 begin, Int32 until, Int32 size, Delegate<Void, Int32> body)
    {
        __from = begin;
        __to = until;
        __size = size;
        __body = body;
    }

    internal Void Run(Int32 chunk)
    {
        Int32 start = __from + chunk * __size;
        Int32 end = start + __size;

        if (end > __to || end < start)
            end = __to;

        Par.Enter();

        try
        {
            for (Int32 i = start; i < end; i++)
                __body(i);
        }
        finally
        {
            Par.Leave();
        }
    }
}

internal sealed class ForStateChunks
{
    private Int32 __from;
    private Int32 __to;
    private Int32 __size;
    private Delegate<Void, Int32, LoomState> __body;
    private LoomState __state;

    internal ForStateChunks(Int32 begin, Int32 until, Int32 size, Delegate<Void, Int32, LoomState> body, LoomState state)
    {
        __from = begin;
        __to = until;
        __size = size;
        __body = body;
        __state = state;
    }

    internal Void Run(Int32 chunk, ParallelLoopState loop)
    {
        Int32 start = __from + chunk * __size;
        Int32 end = start + __size;

        if (end > __to || end < start)
            end = __to;

        Par.Enter();

        try
        {
            for (Int32 i = start; i < end && !__state.IsStopped; i++)
                __body(i, __state);
        }
        finally
        {
            Par.Leave();
        }

        if (__state.IsStopped)
            loop.Stop();
    }
}

internal sealed class ForLocalChunks<L>
{
    private Int32 __from;
    private Int32 __to;
    private Int32 __size;
    private Delegate<L, Int32, L> __body;
    private Delegate<Void, L> __merge;

    internal ForLocalChunks(Int32 begin, Int32 until, Int32 size, Delegate<L, Int32, L> body, Delegate<Void, L> merge)
    {
        __from = begin;
        __to = until;
        __size = size;
        __body = body;
        __merge = merge;
    }

    internal L Run(Int32 chunk, ParallelLoopState loop, L local)
    {
        Int32 start = __from + chunk * __size;
        Int32 end = start + __size;

        if (end > __to || end < start)
            end = __to;

        Par.Enter();

        try
        {
            for (Int32 i = start; i < end; i++)
                local = __body(i, local);
        }
        finally
        {
            Par.Leave();
        }

        return local;
    }

    // The calls do not overlap.
    internal Void Finish(L local)
    {
        lock (this)
            __merge(local);
    }
}

internal sealed class StepBody
{
    private Int32 __from;
    private Int32 __step;
    private Delegate<Void, Int32> __body;

    internal StepBody(Int32 begin, Int32 step, Delegate<Void, Int32> body)
    {
        __from = begin;
        __step = step;
        __body = body;
    }

    internal Void Run(Int32 index)
    {
        __body(__from + index * __step);
    }
}

internal sealed class ForEachBody<T>
{
    private List<T> __items;
    private Delegate<Void, T> __body;

    internal ForEachBody(List<T> items, Delegate<Void, T> body)
    {
        __items = items;
        __body = body;
    }

    internal Void Run(Int32 index)
    {
        __body(__items[index]);
    }
}

internal sealed class Rows2D
{
    private Int32 __from;
    private Int32 __to;
    private Delegate<Void, Int32, Int32> __body;

    internal Rows2D(Int32 begin, Int32 until, Delegate<Void, Int32, Int32> body)
    {
        __from = begin;
        __to = until;
        __body = body;
    }

    internal Void Run(Int32 row)
    {
        for (Int32 j = __from; j < __to; j++)
            __body(row, j);
    }
}

internal sealed class InvokeBranches
{
    private Delegate<Void>[] __branches;

    internal InvokeBranches(Delegate<Void>[] branches)
    {
        __branches = branches;
    }

    internal Void Run(Int32 index)
    {
        Delegate<Void> branch = __branches[index];
        branch();
    }
}

internal sealed class ReduceParts<T>
{
    private List<T> __items;
    private Int32 __size;
    private Delegate<T, T, T> __op;
    private T __identity;
    private T[] __partial;

    internal ReduceParts(List<T> items, Int32 size, Delegate<T, T, T> op, T identity, T[] partial)
    {
        __items = items;
        __size = size;
        __op = op;
        __identity = identity;
        __partial = partial;
    }

    internal Void Run(Int32 part)
    {
        Int32 start = part * __size;
        Int32 end = start + __size;

        if (end > __items.Count)
            end = __items.Count;

        T value = __identity;
        for (Int32 i = start; i < end; i++)
            value = __op(value, __items[i]);

        __partial[part] = value;
    }
}

internal sealed class ScanParts<T>
{
    private T[] __source;
    private T[] __result;
    private Int32 __size;
    private Delegate<T, T, T> __op;
    private T __identity;
    private T[] __totals;

    internal ScanParts(T[] source, T[] result, Int32 size, Delegate<T, T, T> op, T identity, T[] totals)
    {
        __source = source;
        __result = result;
        __size = size;
        __op = op;
        __identity = identity;
        __totals = totals;
    }

    // The scan of a part, alone.
    internal Void Scan(Int32 part)
    {
        Int32 start = part * __size;
        Int32 end = start + __size;

        if (end > __source.Length)
            end = __source.Length;

        T value = __identity;
        for (Int32 i = start; i < end; i++)
        {
            value = __op(value, __source[i]);
            __result[i] = value;
        }

        __totals[part] = value;
    }

    // The total of the parts before it is added to each item of the part (totals holds it now).
    internal Void Add(Int32 part)
    {
        Int32 start = part * __size;
        Int32 end = start + __size;

        if (end > __source.Length)
            end = __source.Length;

        T carry = __totals[part];
        for (Int32 i = start; i < end; i++)
            __result[i] = __op(carry, __result[i]);
    }
}

internal sealed class KernelChunks
{
    private Int32 __n;
    private Int32 __size;
    private Delegate<Void, Int32, Int32> __block;

    internal KernelChunks(Int32 n, Int32 size, Delegate<Void, Int32, Int32> block)
    {
        __n = n;
        __size = size;
        __block = block;
    }

    internal Void Run(Int32 chunk)
    {
        Int32 start = chunk * __size;
        Int32 end = start + __size;

        if (end > __n)
            end = __n;

        Par.Enter();

        try
        {
            __block(start, end);
        }
        finally
        {
            Par.Leave();
        }
    }
}

internal sealed class Tiles2D
{
    private Int32 __columns;
    private Delegate<Void, Int32, Int32, Int32, Int32> __block;

    internal Tiles2D(Int32 columns, Delegate<Void, Int32, Int32, Int32, Int32> block)
    {
        __columns = columns;
        __block = block;
    }

    internal Void Run(Int32 rowFrom, Int32 rowTo)
    {
        __block(rowFrom, rowTo, 0, __columns);
    }
}

// What a worker of a team knows: its number, the size of the team, and the barrier of the phases.
public sealed class TeamContext
{
    private Int32 __id;
    private Int32 __count;
    private Barrier __barrier;
    private CancellationToken __token;

    internal TeamContext(Int32 id, Int32 count, Barrier barrier, CancellationToken token)
    {
        __id = id;
        __count = count;
        __barrier = barrier;
        __token = token;
    }

    public Int32 Id => __id;

    public Int32 Count => __count;

    // The workers wait here for each other (the end of a phase).
    public Void Sync()
    {
        __token.ThrowIfCancellationRequested();
        __barrier.SignalAndWait();
    }

    // The range of [0, n) that the worker has when the team shares the work equally.
    public Int32 From(Int32 n)
    {
        return (Int32)((Int64)n * __id / __count);
    }

    public Int32 To(Int32 n)
    {
        return (Int32)((Int64)n * (__id + 1) / __count);
    }
}

internal sealed class TeamRun
{
    internal Int32 Workers;
    internal Delegate<Void, TeamContext> Body;
    internal Barrier Barrier;
    internal CancellationToken Token;
    internal List<Exception> Errors = new List<Exception>();

    internal TeamRun(Int32 workers, Delegate<Void, TeamContext> body, CancellationToken token)
    {
        Workers = workers;
        Body = body;
        Token = token;
        Barrier = new Barrier(workers);
    }
}

internal sealed class TeamWorker
{
    private TeamRun __run;
    private Int32 __id;

    internal TeamWorker(TeamRun run, Int32 id)
    {
        __run = run;
        __id = id;
    }

    internal Void Work()
    {
        TeamContext context = new TeamContext(__id, __run.Workers, __run.Barrier, __run.Token);

        try
        {
            __run.Body(context);
        }
        catch (Exception e)
        {
            lock (__run)
                __run.Errors.Add(e);

            // The ones that wait for this worker go on.
            __run.Barrier.RemoveParticipant();
        }
    }
}
