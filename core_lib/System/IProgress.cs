/*
 *  System.dll
 *
 *  IProgress<T> and Progress<T>: the report of the progress of an operation.
 */

////////// ////////// ////////// ////////// //////////

public interface IProgress<in T>
{
    Void Report(T value);
}

// A progress that calls a delegate for each report (in the thread that reports: there is no context to post to).
public class Progress<T> : IProgress<T>
{
    public Progress()
    {
    }

    public Progress(Action<T> handler)
    {
        __handler = handler;
    }

    public Void Report(T value)
    {
        if (__handler.HasValue)
        {
            Action<T> handler = __handler.Value;
            handler(value);
        }
    }

    private Action<T>? __handler;
}
