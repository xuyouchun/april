// Process that runs along the program: the pipes (input, output, error), the exit code, WaitForExit with a time, WaitForExitAsync, Kill, the events
// (OutputDataReceived, ErrorDataReceived, Exited) and the reading of lines while the process still runs.

/* EXPECT

echo hello True 0 True
exit 3
sort apple,fig,pear 0
error oops []
nopipe True
lines True True True [] True
async asynchronous 0
kill False True True True True
cancel True
events one,two,<end> 1 0
missing True
done

*/

/* EXPECT

echo hello True 0 True
exit 3
sort apple,fig,pear 0
error oops []
nopipe True
lines True True True [] True
async asynchronous 0
kill False True True True True
cancel True
events one,two,<end> 1 0
missing True
done

*/

import System;

using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using language async;
using language csharp;

class Program
{
    static Boolean windows = Path.DirectorySeparatorChar == '\\';

    // A command that runs for a long time.
    static String Sleeper() => windows? "ping -n 30 127.0.0.1 > nul" : "sleep 30";

    static ProcessStartInfo Redirected(String command)
    {
        ProcessStartInfo info = new ProcessStartInfo(command);
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        info.RedirectStandardInput = true;

        return info;
    }

    static Task<String> Pipeline()
    {
        // The output, the exit code.
        Process echo = Process.Start("echo hello");
        String text = echo.StandardOutput.ReadToEnd().Trim();
        echo.WaitForExit();
        Console.WriteLine("echo " + text + " " + echo.HasExited + " " + echo.ExitCode + " " + (echo.Id > 0));

        Process failing = Process.Start(new ProcessStartInfo("exit 3"));
        failing.WaitForExit();
        Console.WriteLine("exit " + failing.ExitCode);

        // The standard input: sort reads the lines until the end, and writes them in order.
        Process sort = Process.Start(Redirected("sort"));
        sort.StandardInput.WriteLine("pear");
        sort.StandardInput.WriteLine("apple");
        sort.StandardInput.WriteLine("fig");
        sort.StandardInput.Close();
        String sorted = sort.StandardOutput.ReadToEnd().Replace("\r", "").Trim().Replace("\n", ",");
        sort.WaitForExit();
        Console.WriteLine("sort " + sorted + " " + sort.ExitCode);

        // The error.
        ProcessStartInfo errorInfo = new ProcessStartInfo(windows? "echo oops 1>&2" : "echo oops >&2");
        errorInfo.RedirectStandardError = true;
        errorInfo.RedirectStandardOutput = true;
        Process error = Process.Start(errorInfo);
        Console.WriteLine("error " + error.StandardError.ReadToEnd().Trim() + " [" + error.StandardOutput.ReadToEnd().Trim() + "]");
        error.WaitForExit();

        // The pipes are not there when they are not redirected.
        Process plain = Process.Start(new ProcessStartInfo("exit 0"));
        Boolean noPipe = false;
        try
        {
            Object o = plain.StandardOutput;
        }
        catch (InvalidOperationException)
        {
            noPipe = true;
        }

        plain.WaitForExit();
        Console.WriteLine("nopipe " + noPipe);

        // A line is read while the process still runs: the answer of a command that waits for its input.
        Process lines = Process.Start(Redirected(windows? "more" : "cat"));
        lines.StandardInput.WriteLine("first");
        String one = lines.StandardOutput.ReadLine();
        Boolean running = !lines.HasExited;
        lines.StandardInput.WriteLine("second");
        String two = lines.StandardOutput.ReadLine();
        lines.StandardInput.Close();
        String rest = lines.StandardOutput.ReadToEnd();
        lines.WaitForExit();
        Console.WriteLine("lines " + one.Trim().EndsWith("first") + " " + running + " " + two.Trim().EndsWith("second") + " [" + rest.Trim() + "] " + lines.HasExited);

        // The async methods.
        Process async = Process.Start(Redirected("echo asynchronous"));
        String asyncText = await async.StandardOutput.ReadToEndAsync();
        await async.WaitForExitAsync();
        Console.WriteLine("async " + asyncText.Trim() + " " + async.ExitCode);

        // The time of the wait, Kill.
        Process sleeper = Process.Start(new ProcessStartInfo(Sleeper()));
        Boolean early = sleeper.WaitForExit(100);
        Boolean alive = !sleeper.HasExited;
        sleeper.Kill();
        Boolean ended = sleeper.WaitForExit(10000);
        Console.WriteLine("kill " + early + " " + alive + " " + ended + " " + sleeper.HasExited + " " + (sleeper.ExitCode != 0));

        // The wait is canceled.
        Process slow = Process.Start(new ProcessStartInfo(Sleeper()));
        CancellationTokenSource source = new CancellationTokenSource();
        source.CancelAfter(200);
        Boolean canceled = false;
        try
        {
            await slow.WaitForExitAsync(source.Token);
        }
        catch (OperationCanceledException)
        {
            canceled = true;
        }

        slow.Kill();
        slow.WaitForExit();
        Console.WriteLine("cancel " + canceled);

        // The events: the lines, the end of the output (a null line), Exited.
        ProcessStartInfo eventInfo = new ProcessStartInfo("echo one && echo two");
        eventInfo.RedirectStandardOutput = true;
        Process events = new Process();
        events.StartInfo = eventInfo;

        List<String> received = new List<String>();
        List<String> finished = new List<String>();
        events.OutputDataReceived += (sender, args) => { lock (received) { received.Add(args.Data == null? "<end>" : args.Data.Trim()); } };
        events.Exited += (sender, args) => { lock (finished) { finished.Add("exited"); } };
        events.EnableRaisingEvents = true;
        events.Start();
        events.BeginOutputReadLine();
        events.WaitForExit();

        // Exited is raised by a thread of the pool after the end.
        for (Int32 k = 0; k < 100 && finished.Count == 0; k++)
            await Task.Delay(20);

        Console.WriteLine("events " + String.Join(",", received.ToArray()) + " " + finished.Count + " " + events.ExitCode);

        events.Close();
        sort.Dispose();

        // A command that cannot start is not an error of the program: the shell says it (the code is not 0).
        ProcessStartInfo missingInfo = new ProcessStartInfo("this-command-does-not-exist-anywhere");
        missingInfo.RedirectStandardError = true;
        Process missing = Process.Start(missingInfo);
        missing.WaitForExit();
        Console.WriteLine("missing " + (missing.ExitCode != 0));

        return "done";
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Pipeline().Result);
    }
}
