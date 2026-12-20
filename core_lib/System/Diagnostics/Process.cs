/*
 *  System.dll
 *
 *  Process, Debug, Debugger: the processes that run along the program, and the tools of the debugging.
 */

using IO;
using Threading;
using Threading.Tasks;

namespace Diagnostics;

////////// ////////// ////////// ////////// //////////

// What a process is started with. The command (FileName and Arguments) is run by the shell (cmd /c on Windows, sh -c). The standard input, output
// and error are pipes of the program when they are redirected, else the process has those of the program.
public class ProcessStartInfo
{
    public ProcessStartInfo()
    {
        FileName = "";
        Arguments = "";
        WorkingDirectory = "";
    }

    public ProcessStartInfo(String fileName)
    {
        FileName = fileName;
        Arguments = "";
        WorkingDirectory = "";
    }

    public ProcessStartInfo(String fileName, String arguments)
    {
        FileName = fileName;
        Arguments = arguments;
        WorkingDirectory = "";
    }

    public String FileName
    {
        get { return __fileName; }
        set { __fileName = value; }
    }

    public String Arguments
    {
        get { return __arguments; }
        set { __arguments = value; }
    }

    // The directory that the process starts in ("": the one of the program).
    public String WorkingDirectory
    {
        get { return __directory; }
        set { __directory = value; }
    }

    // Whether the standard input is written by the program (Process.StandardInput), the output and the error are read by it (StandardOutput,
    // StandardError: ReadLine, ReadToEnd and their Async, or BeginOutputReadLine).
    public Boolean RedirectStandardInput
    {
        get { return __redirectInput; }
        set { __redirectInput = value; }
    }

    public Boolean RedirectStandardOutput
    {
        get { return __redirect; }
        set { __redirect = value; }
    }

    public Boolean RedirectStandardError
    {
        get { return __redirectError; }
        set { __redirectError = value; }
    }

    // UseShellExecute has no effect: the command is always run by the shell. CreateNoWindow: no console window is opened for it (on Windows).
    public Boolean UseShellExecute
    {
        get { return __useShell; }
        set { __useShell = value; }
    }

    public Boolean CreateNoWindow
    {
        get { return __noWindow; }
        set { __noWindow = value; }
    }

    private String __fileName;
    private String __arguments;
    private String __directory;
    private Boolean __redirectInput;
    private Boolean __redirect;
    private Boolean __redirectError;
    private Boolean __useShell;
    private Boolean __noWindow;
}

// A line that the process wrote (Data), or null: the end of the output.
public class DataReceivedEventArgs : EventArgs
{
    public DataReceivedEventArgs(String? data)
    {
        __data = data;
    }

    public String? Data => __data;

    private String? __data;
}

// The pipe of a process: the standard input (written), the output and the error (read). Reading waits for the bytes (the other threads go on).
internal class ProcessPipeStream : Stream
{
    public ProcessPipeStream(Int64 handle, Int32 which)
    {
        __handle = handle;
        __which = which;
    }

    public override Boolean CanRead => __which != 0;

    public override Boolean CanWrite => __which == 0;

    public override Boolean CanSeek => false;

    public override Int64 Length { get { throw new NotSupportedException(); } }

    public override Int64 Position
    {
        get { throw new NotSupportedException(); }
        set { throw new NotSupportedException(); }
    }

    public override Int32 Read(UInt8[] buffer, Int32 offset, Int32 count)
    {
        if (__which == 0)
            throw new NotSupportedException();

        if (offset < 0 || count < 0 || offset > buffer.Length || count > buffer.Length - offset)
            throw new OutOfRangeException();

        if (count == 0 || __closed)
            return 0;

        Int32 n = Internal.Process_Read(__handle, __which, Ptr.AddressOf(buffer, offset), count);
        return n < 0? 0 : n;
    }

    public override Void Write(UInt8[] buffer, Int32 offset, Int32 count)
    {
        if (__which != 0)
            throw new NotSupportedException();

        if (offset < 0 || count < 0 || offset > buffer.Length || count > buffer.Length - offset)
            throw new OutOfRangeException();

        Int32 done = 0;
        while (done < count)
        {
            if (__closed)
                throw new InvalidOperationException("the standard input is closed");

            Int32 n = Internal.Process_Write(__handle, Ptr.AddressOf(buffer, offset + done), count - done);
            if (n <= 0)
                throw new InvalidOperationException("the process does not read its standard input");

            done = done + n;
        }
    }

    public override Void Flush()
    {
    }

    public override Int64 Seek(Int64 offset, SeekOrigin origin) { throw new NotSupportedException(); }

    public override Void SetLength(Int64 value) { throw new NotSupportedException(); }

    // The standard input is closed: the process reads its end.
    public override Void Close()
    {
        if (__which == 0 && !__closed)
            Internal.Process_CloseInput(__handle);

        __closed = true;
    }

    private Int64 __handle;
    private Int32 __which;
    private Boolean __closed;
}

// A process that runs along the program (Start does not wait): it is read and written through its pipes, waited for (WaitForExit,
// WaitForExitAsync), and ended (Kill). Process.Start(command) is the same as a ProcessStartInfo that redirects the output.
//
// Kill ends the process and what it started (a job on Windows, the group of the process on the others). The events (OutputDataReceived,
// ErrorDataReceived after BeginOutputReadLine, BeginErrorReadLine, and Exited when EnableRaisingEvents is true) are raised by a thread of the pool.
public class Process : IDisposable
{
    public event Delegate<Void, Object?, DataReceivedEventArgs> OutputDataReceived;

    public event Delegate<Void, Object?, DataReceivedEventArgs> ErrorDataReceived;

    public event Delegate<Void, Object?, EventArgs> Exited;

    private Process(Int32 id, String name)
    {
        __id = id;
        __name = name;
    }

    // A process that is not started: set StartInfo, then Start().
    public Process()
    {
        __name = "";
        __info = new ProcessStartInfo();
    }

    // The process that runs the program.
    public static Process GetCurrentProcess() => new Process(Environment.ProcessId, "april");

    // Starts the command and does not wait; its output is redirected (StandardOutput).
    public static Process Start(String fileName)
    {
        ProcessStartInfo info = new ProcessStartInfo(fileName);
        info.RedirectStandardOutput = true;

        return Start(info);
    }

    public static Process Start(String fileName, String arguments)
    {
        ProcessStartInfo info = new ProcessStartInfo(fileName, arguments);
        info.RedirectStandardOutput = true;

        return Start(info);
    }

    public static Process Start(ProcessStartInfo info)
    {
        Process process = new Process();
        process.StartInfo = info;
        process.Start();

        return process;
    }

    public ProcessStartInfo StartInfo
    {
        get { return __info; }
        set
        {
            if (value == null)
                throw new ArgumentException();

            __info = value;
        }
    }

    // Starts the process of StartInfo; true when it started.
    public Boolean Start()
    {
        if (__handle != 0)
            throw new InvalidOperationException("the process is started already");

        ProcessStartInfo info = __info;
        if (info == null || info.FileName.Length == 0)
            throw new ArgumentException();

        String command = info.Arguments.Length == 0? info.FileName : info.FileName + " " + info.Arguments;
        Int32 flags = (info.RedirectStandardInput? 1 : 0) | (info.RedirectStandardOutput? 2 : 0) | (info.RedirectStandardError? 4 : 0)
                    | (info.CreateNoWindow? 8 : 0);

        Int64 handle = Internal.Process_Start(command, info.WorkingDirectory.Length == 0? null : info.WorkingDirectory, flags);
        if (handle < 0)
            throw new InvalidOperationException("the process could not be started: " + info.FileName);

        __handle = handle;
        __id = Internal.Process_Id(handle);
        __name = info.FileName;

        if (info.RedirectStandardInput)
        {
            StreamWriter input = new StreamWriter(new ProcessPipeStream(handle, 0));
            input.AutoFlush = true;
            __input = input;
        }

        if (info.RedirectStandardOutput)
            __output = new StreamReader(new ProcessPipeStream(handle, 1));

        if (info.RedirectStandardError)
            __error = new StreamReader(new ProcessPipeStream(handle, 2));

        if (__raising)
            Task.Run(() => __WatchExit());

        return true;
    }

    public Int32 Id => __id;

    public String ProcessName => __name;

    // Whether the process has ended.
    public Boolean HasExited
    {
        get
        {
            if (__handle == 0)
                return false;

            if (__exited)
                return true;

            if (Internal.Process_Wait(__handle, 0) == 0)
                return false;

            __Ended();
            return true;
        }
    }

    // The code of the process that has ended (an InvalidOperationException while it runs).
    public Int32 ExitCode
    {
        get
        {
            if (!HasExited)
                throw new InvalidOperationException("the process has not exited");

            return __exitCode;
        }
    }

    // The standard input: write to it, close it (Close) to give the process its end. It needs RedirectStandardInput.
    public StreamWriter StandardInput
    {
        get
        {
            if (__input == null)
                throw new InvalidOperationException("the standard input is not redirected");

            return __input;
        }
    }

    // The output and the error of the process, read by line or to the end: they need RedirectStandardOutput and RedirectStandardError.
    public StreamReader StandardOutput
    {
        get
        {
            if (__output == null)
                throw new InvalidOperationException("the standard output is not redirected");

            return __output;
        }
    }

    public StreamReader StandardError
    {
        get
        {
            if (__error == null)
                throw new InvalidOperationException("the standard error is not redirected");

            return __error;
        }
    }

    // Waits until the process has ended (and the lines that BeginOutputReadLine and BeginErrorReadLine read have been given to the events).
    public Void WaitForExit()
    {
        if (__handle == 0)
            return;

        Internal.Process_Wait(__handle, -1);
        __Ended();

        if (__outputTask != null)
            __outputTask.Wait();

        if (__errorTask != null)
            __errorTask.Wait();
    }

    // Waits at most the milliseconds; false when the process still runs.
    public Boolean WaitForExit(Int32 milliseconds)
    {
        if (__handle == 0)
            return true;

        if (Internal.Process_Wait(__handle, milliseconds) == 0)
            return false;

        __Ended();
        return true;
    }

    public Task WaitForExitAsync()
    {
        return WaitForExitAsync(CancellationToken.None);
    }

    // The task ends when the process has ended; when the token is canceled first the task is canceled (the process goes on).
    public Task WaitForExitAsync(CancellationToken cancellationToken)
    {
        if (!cancellationToken.CanBeCanceled)
        {
            await Task.Run(() => WaitForExit());
            return;
        }

        for (;;)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Boolean done = await Task.Run<Boolean>(() => WaitForExit(50));
            if (done)
                return;
        }
    }

    // Ends the process and what it started.
    public Void Kill()
    {
        if (__handle == 0)
            throw new InvalidOperationException("the process is not started");

        Internal.Process_Kill(__handle);
    }

    public Void Kill(Boolean entireProcessTree)
    {
        Kill();
    }

    // Reads the output (the error) line by line in the background and raises OutputDataReceived (ErrorDataReceived) for each; the last event
    // has a null Data.
    public Void BeginOutputReadLine()
    {
        if (__output == null)
            throw new InvalidOperationException("the standard output is not redirected");

        if (__outputTask != null)
            throw new InvalidOperationException("the output is read already");

        __outputTask = Task.Run(() => __PumpOutput());
    }

    public Void BeginErrorReadLine()
    {
        if (__error == null)
            throw new InvalidOperationException("the standard error is not redirected");

        if (__errorTask != null)
            throw new InvalidOperationException("the error is read already");

        __errorTask = Task.Run(() => __PumpError());
    }

    // Whether Exited is raised when the process ends.
    public Boolean EnableRaisingEvents
    {
        get { return __raising; }
        set
        {
            if (value && !__raising && __handle != 0)
                Task.Run(() => __WatchExit());

            __raising = value;
        }
    }

    public Void Close()
    {
        if (__handle != 0)
        {
            Internal.Process_Close(__handle);
            __handle = 0;
        }
    }

    public Void Dispose()
    {
        Close();
    }

    private Void __Ended()
    {
        if (__exited)
            return;

        __exitCode = Internal.Process_ExitCode(__handle);
        __exited = true;
    }

    private Void __PumpOutput()
    {
        for (;;)
        {
            String? line = __output.ReadLine();

            if (OutputDataReceived != null)
                OutputDataReceived(this, new DataReceivedEventArgs(line));

            if (line == null)
                return;
        }
    }

    private Void __PumpError()
    {
        for (;;)
        {
            String? line = __error.ReadLine();

            if (ErrorDataReceived != null)
                ErrorDataReceived(this, new DataReceivedEventArgs(line));

            if (line == null)
                return;
        }
    }

    private Void __WatchExit()
    {
        Int64 handle = __handle;
        Internal.Process_Wait(handle, -1);
        __Ended();

        if (__outputTask != null)
            __outputTask.Wait();

        if (__errorTask != null)
            __errorTask.Wait();

        if (Exited != null)
            Exited(this, EventArgs.Empty);
    }

    private Int64 __handle;
    private Int32 __id;
    private String __name;
    private ProcessStartInfo __info;
    private Boolean __exited;
    private Int32 __exitCode;
    private Boolean __raising;
    private StreamWriter? __input;
    private StreamReader? __output;
    private StreamReader? __error;
    private Task? __outputTask;
    private Task? __errorTask;
}

////////// ////////// ////////// ////////// //////////

// An assertion that failed.
public class AssertionFailedException : SystemException
{
    public AssertionFailedException() { }

    public AssertionFailedException(String? message) : base(message) { }
}

// The checks of the program while it is made. They run when Enabled is true (it is by default): a check that fails writes its message
// to the standard error, and raises AssertionFailedException.
public static class Debug
{
    public static Boolean Enabled
    {
        get { return __enabled; }
        set { __enabled = value; }
    }

    public static Void Assert(Boolean condition)
    {
        if (__enabled && !condition)
            Fail("Assertion failed.");
    }

    public static Void Assert(Boolean condition, String? message)
    {
        if (__enabled && !condition)
            Fail(message == null? "Assertion failed." : message);
    }

    public static Void Fail(String? message)
    {
        String text = message == null? "Assertion failed." : message;

        Console.Error.WriteLine("Debug.Fail: " + text);
        throw new AssertionFailedException(text);
    }

    // Writes the text to the standard error (when Enabled).
    public static Void WriteLine(String? message)
    {
        if (__enabled)
            Console.Error.WriteLine(message == null? "" : message);
    }

    public static Void Write(String? message)
    {
        if (__enabled && message != null)
            Console.Error.Write(message);
    }

    public static Void WriteLineIf(Boolean condition, String? message)
    {
        if (condition)
            WriteLine(message);
    }

    private static Boolean __enabled = true;
}

// The debugger: there is none.
public static class Debugger
{
    public static Boolean IsAttached => false;

    public static Void Break()
    {
    }

    public static Boolean Launch() => false;
}
