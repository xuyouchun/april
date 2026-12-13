// Channels: unbounded and bounded, the readers and the writers that wait, the back-pressure of a channel that is full, Complete (with an error), the
// cancellation of a wait, ReadAllAsync, and the modes of a channel that is full that drop a value.

/* EXPECT

unbounded TrueTrueTrue 1 TrueTrue 12 True
read 3 False
woken 10
sum 7450 False False
full TrueTrueFalse 2
space True True
complete 5 True False True
error broken
cancel True
drops 23 13 12 True
done

*/

import System;

using System;
using System.Collections;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using language async;
using language csharp;

class Program
{
    static Task<Int32> Consume(ChannelReader<Int32> reader)
    {
        Int32 sum = 0;
        await foreach (Int32 value in reader.ReadAllAsync())
            sum += value;

        return sum;
    }

    static Task Produce(ChannelWriter<Int32> writer, Int32 first, Int32 count)
    {
        for (Int32 i = 0; i < count; i++)
            await writer.WriteAsync(first + i);
    }

    static Task<String> Run()
    {
        // The unbounded channel: TryWrite never waits, TryRead takes in order.
        Channel<Int32> unbounded = Channel.CreateUnbounded<Int32>();
        Boolean w1 = unbounded.Writer.TryWrite(1), w2 = unbounded.Writer.TryWrite(2), w3 = unbounded.Writer.TryWrite(3);
        Int32 a, b, c, d;
        Boolean r1 = unbounded.Reader.TryRead(out a), r2 = unbounded.Reader.TryRead(out b);
        Console.WriteLine("unbounded " + w1 + w2 + w3 + " " + unbounded.Reader.Count + " " + r1 + r2 + " " + a + b + " " + unbounded.Reader.CanCount);

        // A reader that waits is woken by the write.
        Task<Int32> waiting = unbounded.Reader.ReadAsync();
        Task<Int32> drained = unbounded.Reader.ReadAsync();
        Console.WriteLine("read " + (await waiting) + " " + unbounded.Reader.TryRead(out d));
        unbounded.Writer.TryWrite(10);
        Console.WriteLine("woken " + (await drained));

        // The producer and the consumer: the bounded channel makes the producer wait.
        Channel<Int32> bounded = Channel.CreateBounded<Int32>(2);
        Task<Int32> total = Consume(bounded.Reader);
        Task p1 = Produce(bounded.Writer, 0, 50);
        Task p2 = Produce(bounded.Writer, 100, 50);
        await p1;
        await p2;
        bounded.Writer.Complete();
        Console.WriteLine("sum " + (await total) + " " + (bounded.Writer.TryWrite(1)) + " " + (await bounded.Reader.WaitToReadAsync()));
        await bounded.Reader.Completion;

        Channel<Int32> small = Channel.CreateBounded<Int32>(2);
        Console.WriteLine("full " + small.Writer.TryWrite(1) + small.Writer.TryWrite(2) + small.Writer.TryWrite(3) + " " + small.Reader.Count);
        Task<Boolean> blocked = small.Writer.WaitToWriteAsync();
        small.Reader.TryRead(out a);
        Console.WriteLine("space " + (await blocked) + " " + small.Writer.TryWrite(3));

        // Complete: the items that are there are read, then the end; with an error the end is that error.
        small.Writer.Complete();
        Int32 got = 0;
        while (small.Reader.TryRead(out a))
            got += a;
        Boolean closed = false;
        try { await small.Reader.ReadAsync(); } catch (ChannelClosedException) { closed = true; }
        Boolean twice = small.Writer.TryComplete();
        Console.WriteLine("complete " + got + " " + closed + " " + twice + " " + small.Reader.Completion.IsCompleted);

        Channel<String> failing = Channel.CreateUnbounded<String>();
        failing.Writer.Complete(new InvalidOperationException("broken"));
        String message = "";
        try { await failing.Reader.WaitToReadAsync(); } catch (InvalidOperationException e) { message = e.Message; }
        Console.WriteLine("error " + message);

        // A wait that is canceled.
        Channel<Int32> idle = Channel.CreateUnbounded<Int32>();
        CancellationTokenSource source = new CancellationTokenSource();
        Task<Int32> pending = idle.Reader.ReadAsync(source.Token);
        source.Cancel();
        Boolean canceled = false;
        try { await pending; } catch (OperationCanceledException) { canceled = true; }
        Console.WriteLine("cancel " + canceled);

        // A channel that is full and drops.
        BoundedChannelOptions oldest = new BoundedChannelOptions(2);
        oldest.FullMode = BoundedChannelFullMode.DropOldest;
        Channel<Int32> dropOldest = Channel.CreateBounded<Int32>(oldest);
        dropOldest.Writer.TryWrite(1); dropOldest.Writer.TryWrite(2); dropOldest.Writer.TryWrite(3);
        BoundedChannelOptions newest = new BoundedChannelOptions(2);
        newest.FullMode = BoundedChannelFullMode.DropNewest;
        Channel<Int32> dropNewest = Channel.CreateBounded<Int32>(newest);
        dropNewest.Writer.TryWrite(1); dropNewest.Writer.TryWrite(2); dropNewest.Writer.TryWrite(3);
        BoundedChannelOptions write = new BoundedChannelOptions(2);
        write.FullMode = BoundedChannelFullMode.DropWrite;
        Channel<Int32> dropWrite = Channel.CreateBounded<Int32>(write);
        Boolean accepted = dropWrite.Writer.TryWrite(1) && dropWrite.Writer.TryWrite(2) && dropWrite.Writer.TryWrite(3);
        Int32 x, y;
        dropOldest.Reader.TryRead(out x); dropOldest.Reader.TryRead(out y);
        String s1 = "" + x + y;
        dropNewest.Reader.TryRead(out x); dropNewest.Reader.TryRead(out y);
        String s2 = "" + x + y;
        dropWrite.Reader.TryRead(out x); dropWrite.Reader.TryRead(out y);
        Console.WriteLine("drops " + s1 + " " + s2 + " " + x + y + " " + accepted);

        return "done";
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Run().Result);
    }
}
