/*
 *  System.dll
 *
 *  Channels (System.Threading.Channels): a queue that one side writes to and the other reads from, with waiting that does not hold a thread
 *  (WaitToReadAsync, ReadAsync, WaitToWriteAsync, WriteAsync), unbounded or with a capacity, and a way to say that nothing more comes (Complete).
 *
 *  The names and the members are those of .NET; the tasks are Task (there is no ValueTask here). The waits are made by continuations of tasks, not by
 *  await: a method that awaits in a generic type is not made by the native back end.
 */

namespace Threading.Channels;

using Collections;
using Threading.Tasks;

////////// ////////// ////////// ////////// //////////

// The channel is closed: what is written to it is refused, and what is read is over.
public class ChannelClosedException : InvalidOperationException
{
    public ChannelClosedException() : base("The channel has been closed.")
    {
    }

    public ChannelClosedException(Exception? inner) : base(inner == null ? "The channel has been closed." : "The channel has been closed: " + inner.Message)
    {
    }
}

// What a bounded channel does when it is full and a value is written.
public enum BoundedChannelFullMode
{
    Wait = 0,
    DropNewest = 1,
    DropOldest = 2,
    DropWrite = 3
}

public class ChannelOptions
{
    public Boolean SingleReader { get; set; }

    public Boolean SingleWriter { get; set; }

    public Boolean AllowSynchronousContinuations { get; set; }
}

public class UnboundedChannelOptions : ChannelOptions
{
}

public class BoundedChannelOptions : ChannelOptions
{
    public BoundedChannelOptions(Int32 capacity)
    {
        if (capacity < 1)
            throw new OutOfRangeException("The capacity must be 1 or more.");

        Capacity = capacity;
        FullMode = BoundedChannelFullMode.Wait;
    }

    public Int32 Capacity { get; set; }

    public BoundedChannelFullMode FullMode { get; set; }
}

////////// ////////// ////////// ////////// //////////

public abstract class ChannelReader<T>
{
    public abstract Task Completion { get; }

    public virtual Boolean CanCount => false;

    public virtual Int32 Count
    {
        get { throw new NotSupportedException("the channel cannot count"); }
    }

    public abstract Boolean TryRead(out T item);

    // The task ends with true when an item can be read, with false when the channel is complete and empty (an exception when it was completed by one).
    public abstract Task<Boolean> WaitToReadAsync(CancellationToken cancellationToken);

    public Task<Boolean> WaitToReadAsync() => WaitToReadAsync(CancellationToken.None);

    // The next item; ChannelClosedException when there is none and there will not be.
    public Task<T> ReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        T item;
        if (TryRead(out item))
            return Task.FromResult(item);

        TaskCompletionSource<T> source = new TaskCompletionSource<T>();
        new ChannelReadOperation<T>(this, source, cancellationToken).Start();
        return source.Task;
    }

    public Task<T> ReadAsync() => ReadAsync(CancellationToken.None);

    // All the items, until the channel is complete.
    public IAsyncEnumerable<T> ReadAllAsync(CancellationToken cancellationToken)
    {
        return new ChannelAsyncEnumerable<T>(this, cancellationToken);
    }

    public IAsyncEnumerable<T> ReadAllAsync() => ReadAllAsync(CancellationToken.None);
}

public abstract class ChannelWriter<T>
{
    public abstract Boolean TryWrite(T item);

    public abstract Task<Boolean> WaitToWriteAsync(CancellationToken cancellationToken);

    public Task<Boolean> WaitToWriteAsync() => WaitToWriteAsync(CancellationToken.None);

    // Writes the item; the task waits when the channel is full (ChannelClosedException when it is complete).
    public Task WriteAsync(T item, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (TryWrite(item))
            return Task.CompletedTask;

        TaskCompletionSource<Boolean> source = new TaskCompletionSource<Boolean>();
        new ChannelWriteOperation<T>(this, item, source, cancellationToken).Start();
        return source.Task;
    }

    public Task WriteAsync(T item) => WriteAsync(item, CancellationToken.None);

    // Says that nothing more is written: false when it was said already.
    public abstract Boolean TryComplete(Exception? error);

    public Boolean TryComplete() => TryComplete(null);

    public Void Complete(Exception? error)
    {
        if (!TryComplete(error))
            throw new ChannelClosedException();
    }

    public Void Complete()
    {
        Complete(null);
    }
}

public abstract class Channel<T>
{
    public ChannelReader<T> Reader { get; protected set; }

    public ChannelWriter<T> Writer { get; protected set; }
}

public static class Channel
{
    public static Channel<T> CreateUnbounded<T>() => new ChannelImplementation<T>(-1, BoundedChannelFullMode.Wait);

    public static Channel<T> CreateUnbounded<T>(UnboundedChannelOptions options) => new ChannelImplementation<T>(-1, BoundedChannelFullMode.Wait);

    public static Channel<T> CreateBounded<T>(Int32 capacity)
    {
        if (capacity < 1)
            throw new OutOfRangeException("The capacity must be 1 or more.");

        return new ChannelImplementation<T>(capacity, BoundedChannelFullMode.Wait);
    }

    public static Channel<T> CreateBounded<T>(BoundedChannelOptions options) => new ChannelImplementation<T>(options.Capacity, options.FullMode);
}

////////// ////////// ////////// ////////// //////////

// The items, the readers and the writers that wait.
internal class ChannelImplementation<T> : Channel<T>
{
    private Queue<T> __items = new Queue<T>();
    private Int32 __capacity;                      // -1: no limit.
    private BoundedChannelFullMode __mode;
    private Boolean __complete;
    private Exception? __error;
    private List<TaskCompletionSource<Boolean>> __readers = new List<TaskCompletionSource<Boolean>>();
    private List<TaskCompletionSource<Boolean>> __writers = new List<TaskCompletionSource<Boolean>>();
    private TaskCompletionSource<Boolean> __completion = new TaskCompletionSource<Boolean>();

    public ChannelImplementation(Int32 capacity, BoundedChannelFullMode mode)
    {
        __capacity = capacity;
        __mode = mode;
        Reader = new ChannelReaderImplementation<T>(this);
        Writer = new ChannelWriterImplementation<T>(this);
    }

    public Task Completion => __completion.Task;

    public Int32 Count
    {
        get
        {
            lock (this)
                return __items.Count;
        }
    }

    // The tasks that wait are ended (outside of the lock).
    private static Void __Wake(List<TaskCompletionSource<Boolean>> waiting, Boolean result)
    {
        for (Int32 i = 0; i < waiting.Count; i++)
            waiting[i].TrySetResult(result);
    }

    public Boolean TryRead(out T item)
    {
        List<TaskCompletionSource<Boolean>> writers = new List<TaskCompletionSource<Boolean>>();
        Boolean done = false;
        Boolean got;

        lock (this)
        {
            if (__items.Count > 0)
            {
                item = __items.Dequeue();
                got = true;

                // A place is free: the writers that wait try again.
                writers.AddRange(__writers);
                __writers.Clear();

                done = __complete && __items.Count == 0;
            }
            else
            {
                item = default(T);
                got = false;
            }
        }

        __Wake(writers, true);

        if (done)
            __Finish();

        return got;
    }

    // The channel is complete and empty: its task ends.
    private Void __Finish()
    {
        if (__error != null)
            __completion.TrySetException(__error);
        else
            __completion.TrySetResult(true);
    }

    public Boolean TryWrite(T item)
    {
        List<TaskCompletionSource<Boolean>> readers = new List<TaskCompletionSource<Boolean>>();

        lock (this)
        {
            if (__complete)
                return false;

            if (__capacity >= 0 && __items.Count >= __capacity)
            {
                if (__mode == BoundedChannelFullMode.Wait)
                    return false;

                if (__mode == BoundedChannelFullMode.DropWrite)
                    return true;

                // DropNewest and DropOldest take out one item of the queue (the newest one is the last: the queue is made again without it).
                if (__mode == BoundedChannelFullMode.DropOldest)
                {
                    __items.Dequeue();
                }
                else
                {
                    T[] all = __items.ToArray();
                    __items = new Queue<T>();
                    for (Int32 i = 0; i < all.Length - 1; i++)
                        __items.Enqueue(all[i]);
                }
            }

            __items.Enqueue(item);

            readers.AddRange(__readers);
            __readers.Clear();
        }

        __Wake(readers, true);
        return true;
    }

    public Task<Boolean> WaitToRead(CancellationToken token)
    {
        TaskCompletionSource<Boolean> source = new TaskCompletionSource<Boolean>();

        lock (this)
        {
            if (__items.Count > 0)
                return Task.FromResult(true);

            if (__complete)
            {
                if (__error != null)
                {
                    TaskCompletionSource<Boolean> failed = new TaskCompletionSource<Boolean>();
                    failed.TrySetException(__error);
                    return failed.Task;
                }

                return Task.FromResult(false);
            }

            __readers.Add(source);
        }

        // A token that is canceled ends the wait.
        token.Register(() => source.TrySetException(new OperationCanceledException()));

        return source.Task;
    }

    public Task<Boolean> WaitToWrite(CancellationToken token)
    {
        TaskCompletionSource<Boolean> source = new TaskCompletionSource<Boolean>();

        lock (this)
        {
            if (__complete)
                return Task.FromResult(false);

            if (__capacity < 0 || __items.Count < __capacity || __mode != BoundedChannelFullMode.Wait)
                return Task.FromResult(true);

            __writers.Add(source);
        }

        token.Register(() => source.TrySetException(new OperationCanceledException()));

        return source.Task;
    }

    public Boolean TryComplete(Exception? error)
    {
        List<TaskCompletionSource<Boolean>> readers = new List<TaskCompletionSource<Boolean>>();
        List<TaskCompletionSource<Boolean>> writers = new List<TaskCompletionSource<Boolean>>();
        Boolean empty;

        lock (this)
        {
            if (__complete)
                return false;

            __complete = true;
            __error = error;

            readers.AddRange(__readers);
            __readers.Clear();
            writers.AddRange(__writers);
            __writers.Clear();
            empty = __items.Count == 0;
        }

        // The readers that waited see that it is over, the writers too.
        __Wake(readers, false);
        __Wake(writers, false);

        if (empty)
            __Finish();

        return true;
    }
}

internal class ChannelReaderImplementation<T> : ChannelReader<T>
{
    private ChannelImplementation<T> __channel;

    public ChannelReaderImplementation(ChannelImplementation<T> channel)
    {
        __channel = channel;
    }

    public override Task Completion => __channel.Completion;

    public override Boolean CanCount => true;

    public override Int32 Count => __channel.Count;

    public override Boolean TryRead(out T item) => __channel.TryRead(out item);

    public override Task<Boolean> WaitToReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return __channel.WaitToRead(cancellationToken);
    }
}

internal class ChannelWriterImplementation<T> : ChannelWriter<T>
{
    private ChannelImplementation<T> __channel;

    public ChannelWriterImplementation(ChannelImplementation<T> channel)
    {
        __channel = channel;
    }

    public override Boolean TryWrite(T item) => __channel.TryWrite(item);

    public override Task<Boolean> WaitToWriteAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return __channel.WaitToWrite(cancellationToken);
    }

    public override Boolean TryComplete(Exception? error) => __channel.TryComplete(error);
}

////////// ////////// ////////// ////////// //////////

// ReadAllAsync: the items one after the other, until the channel is complete (an error of the channel is thrown at the end).
internal class ChannelAsyncEnumerable<T> : IAsyncEnumerable<T>
{
    private ChannelReader<T> __reader;
    private CancellationToken __token;

    public ChannelAsyncEnumerable(ChannelReader<T> reader, CancellationToken token)
    {
        __reader = reader;
        __token = token;
    }

    public IAsyncEnumerator<T> GetAsyncEnumerator() => new ChannelAsyncEnumerator<T>(__reader, __token);
}

internal class ChannelAsyncEnumerator<T> : IAsyncEnumerator<T>
{
    private ChannelReader<T> __reader;
    private CancellationToken __token;
    private T __current;

    public ChannelAsyncEnumerator(ChannelReader<T> reader, CancellationToken token)
    {
        __reader = reader;
        __token = token;
    }

    public T Current => __current;

    public Task<Boolean> MoveNextAsync()
    {
        __token.ThrowIfCancellationRequested();

        if (__reader.TryRead(out __current))
            return Task.FromResult(true);

        __source = new TaskCompletionSource<Boolean>();
        __Wait();
        return __source.Task;
    }

    private TaskCompletionSource<Boolean> __source;

    private Void __Wait()
    {
        __reader.WaitToReadAsync(__token).ContinueWith(task => __Continue(task));
    }

    private Void __Continue(Task<Boolean> task)
    {
        if (task.IsFaulted)
            __source.TrySetException(task.Exception.InnerExceptions[0]);
        else if (task.IsCanceled)
            __source.TrySetCanceled();
        else if (!task.Result)
            __source.TrySetResult(false);
        else if (__reader.TryRead(out __current))
            __source.TrySetResult(true);
        else
            __Wait();
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

////////// ////////// ////////// ////////// //////////

// ReadAsync that had to wait: the continuation tries again (another reader may have taken the item) until it has one, or the channel is over.
internal class ChannelReadOperation<T>
{
    private ChannelReader<T> __reader;
    private TaskCompletionSource<T> __source;
    private CancellationToken __token;

    public ChannelReadOperation(ChannelReader<T> reader, TaskCompletionSource<T> source, CancellationToken token)
    {
        __reader = reader;
        __source = source;
        __token = token;
    }

    public Void Start()
    {
        __reader.WaitToReadAsync(__token).ContinueWith(task => Continue(task));
    }

    private Void Continue(Task<Boolean> task)
    {
        if (task.IsFaulted)
        {
            __source.TrySetException(task.Exception.InnerExceptions[0]);
        }
        else if (task.IsCanceled)
        {
            __source.TrySetCanceled();
        }
        else if (!task.Result)
        {
            __source.TrySetException(new ChannelClosedException());
        }
        else
        {
            T item;
            if (__reader.TryRead(out item))
                __source.TrySetResult(item);
            else
                Start();
        }
    }
}

internal class ChannelWriteOperation<T>
{
    private ChannelWriter<T> __writer;
    private T __item;
    private TaskCompletionSource<Boolean> __source;
    private CancellationToken __token;

    public ChannelWriteOperation(ChannelWriter<T> writer, T item, TaskCompletionSource<Boolean> source, CancellationToken token)
    {
        __writer = writer;
        __item = item;
        __source = source;
        __token = token;
    }

    public Void Start()
    {
        __writer.WaitToWriteAsync(__token).ContinueWith(task => Continue(task));
    }

    private Void Continue(Task<Boolean> task)
    {
        if (task.IsFaulted)
            __source.TrySetException(task.Exception.InnerExceptions[0]);
        else if (task.IsCanceled)
            __source.TrySetCanceled();
        else if (!task.Result)
            __source.TrySetException(new ChannelClosedException());
        else if (__writer.TryWrite(__item))
            __source.TrySetResult(true);
        else
            Start();
    }
}
