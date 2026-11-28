/*
 *  System.dll
 *
 *  Process, Debug, Debugger: the process and the tools of the debugging.
 */

namespace Diagnostics;

////////// ////////// ////////// ////////// //////////

// What a process is started with.
public class ProcessStartInfo
{
    public ProcessStartInfo()
    {
        FileName = "";
        Arguments = "";
    }

    public ProcessStartInfo(String fileName)
    {
        FileName = fileName;
        Arguments = "";
    }

    public ProcessStartInfo(String fileName, String arguments)
    {
        FileName = fileName;
        Arguments = arguments;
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

    // Whether what the process writes to the standard output is kept (StandardOutput). (It is always kept: the process is run to its end.)
    public Boolean RedirectStandardOutput
    {
        get { return __redirect; }
        set { __redirect = value; }
    }

    private String __fileName;
    private String __arguments;
    private Boolean __redirect;
}

// A process: Start runs the command to its end (with the shell), so the process has exited when Start returns; what it wrote to the
// standard output is in StandardOutput, its code in ExitCode. A process that goes on while the program does is not here.
public class Process : IDisposable
{
    private Process(Int32 id, String name)
    {
        __id = id;
        __name = name;
    }

    // The process that runs the program.
    public static Process GetCurrentProcess() => new Process(Environment.ProcessId, "april");

    public static Process Start(String fileName) => Start(new ProcessStartInfo(fileName));

    public static Process Start(String fileName, String arguments) => Start(new ProcessStartInfo(fileName, arguments));

    public static Process Start(ProcessStartInfo info)
    {
        if (info == null || info.FileName.Length == 0)
            throw new ArgumentException();

        String command = info.Arguments.Length == 0? info.FileName : info.FileName + " " + info.Arguments;
        String? result = Internal.Process_Execute(command);

        if (result == null)
            throw new InvalidOperationException("the process could not be started: " + info.FileName);

        Int32 end = result.IndexOf('\n');
        Process process = new Process(0, info.FileName);
        process.__exitCode = Int32.Parse(result.Substring(0, end));
        process.__output = result.Substring(end + 1);
        process.__exited = true;

        return process;
    }

    public Int32 Id => __id;

    public String ProcessName => __name;

    public Boolean HasExited => __exited;

    public Int32 ExitCode
    {
        get
        {
            if (!__exited)
                throw new InvalidOperationException();

            return __exitCode;
        }
    }

    // What the process wrote to the standard output.
    public IO.StringReader StandardOutput => new IO.StringReader(__output == null? "" : __output);

    // The process has ended already.
    public Void WaitForExit()
    {
    }

    public Void Close()
    {
    }

    public Void Dispose()
    {
    }

    private Int32 __id;
    private String __name;
    private Boolean __exited;
    private Int32 __exitCode;
    private String? __output;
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
