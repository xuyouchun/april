/*
 *  System.dll
 *
 *  LoomOptions: how a Loom construct runs (the `with { ... }` of the language).
 */

namespace Threading.Loom;

using Threading.Tasks;

////////// ////////// ////////// ////////// //////////

// How the iterations of a loop are given to the workers.
public enum LoomSchedule
{
    // Chunks that the workers take when they are free (the default).
    Dynamic,

    // One chunk for each worker, all of the same size.
    Static,

    // Chunks that are big at the start and get smaller.
    Guided,
}

// The options of a construct. A construct that gets null uses the defaults.
public class LoomOptions
{
    // The most workers that work at the same time (-1: one for each processor).
    public Int32 Workers = -1;

    // The iterations of a chunk (0: the library chooses).
    public Int32 Chunk = 0;

    public LoomSchedule Schedule = LoomSchedule.Dynamic;

    // The results of a query and the calls of its ForEach are in the order of the input.
    public Boolean Ordered = false;

    // The token that stops the work: it is not started again, and the construct throws OperationCanceledException.
    public CancellationToken Cancel;

    // A reduction combines the same parts in the same order, whatever the number of workers is: the result of a floating point
    // reduction is the same in each run.
    public Boolean Deterministic = false;

    // The writes at indexes that are not the one of the loop are the business of the caller (the checks of the language are off).
    public Boolean AssumeDisjoint = false;

    // A loop in a loop of Loom runs in the thread that has it (true), or it is parallel too (false).
    public Boolean NestedInline = true;

    public LoomOptions()
    {
    }

    public LoomOptions Clone()
    {
        LoomOptions copy = new LoomOptions();
        copy.Workers = Workers;
        copy.Chunk = Chunk;
        copy.Schedule = Schedule;
        copy.Ordered = Ordered;
        copy.Cancel = Cancel;
        copy.Deterministic = Deterministic;
        copy.AssumeDisjoint = AssumeDisjoint;
        copy.NestedInline = NestedInline;

        return copy;
    }

    internal static LoomOptions Of(LoomOptions options)
    {
        return options != null? options : new LoomOptions();
    }

    // The workers that the options allow.
    internal Int32 WorkerCount()
    {
        return Workers > 0? Workers : Environment.ProcessorCount;
    }

    internal ParallelOptions ToParallel()
    {
        ParallelOptions result = new ParallelOptions();
        result.CancellationToken = Cancel;

        if (Workers > 0)
            result.MaxDegreeOfParallelism = Workers;

        return result;
    }
}
