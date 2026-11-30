// Memory<T>, ArrayPool<T>, Buffer, Environment, Process, Debug, Debugger, Progress<T>.

/* EXPECT

memory 3 20 30 99 True 2
pool 16 True 32 True
buffer 8 4 1 2 3 4 67305985 True
environment True True True abc abcd
process 0 hello True april True
debug True True False
progress 1 2 3 6

*/

import System;

using System;
using System.Utilities;
using System.Diagnostics;
using System.IO;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32[] items = new Int32[] { 10, 20, 30, 40, 50 };
        Memory<Int32> all = items;
        Memory<Int32> mid = all.Slice(1, 3);
        mid.Span[2] = 99;
        Console.WriteLine("memory " + mid.Length + " " + mid.Span[0] + " " + mid.Span[1] + " " + items[3] + " " + (all.Slice(4).Length == 1) + " " + mid.Slice(1).Length);

        ArrayPool<Int32> pool = ArrayPool<Int32>.Shared;
        Int32[] rented = pool.Rent(10);
        rented[0] = 7;
        pool.Return(rented);
        Int32[] again = pool.Rent(12);
        Int32[] bigger = pool.Rent(17);
        Console.WriteLine("pool " + rented.Length + " " + ObjectUtility.ReferenceEquals(rented, again) + " " + bigger.Length + " " + (again.Length >= 12));

        Int32[] numbers = new Int32[] { 67305985, 0 };
        UInt8[] bytes = new UInt8[8];
        Buffer.BlockCopy(numbers, 0, bytes, 0, 8);
        Int32[] back = new Int32[2];
        Buffer.BlockCopy(bytes, 0, back, 0, 4);
        Console.WriteLine("buffer " + Buffer.ByteLength(numbers) + " " + Buffer.ByteLength(new Int8[4]) + " " + bytes[0] + " " + bytes[1] + " " + bytes[2] + " " + bytes[3] + " " + back[0]
                          + " " + (Buffer.ByteLength(new Double[2]) == 16));

        Environment.SetEnvironmentVariable("APRIL_TEST_VALUE", "abc");
        String? value = Environment.GetEnvironmentVariable("APRIL_TEST_VALUE");
        Console.WriteLine("environment " + (Environment.ProcessId > 0) + " " + (Environment.MachineName.Length > 0) + " " + (Environment.GetEnvironmentVariable("APRIL_NOT_SET_ANYWHERE") == null) + " "
                          + value + " " + Environment.ExpandEnvironmentVariables("%APRIL_TEST_VALUE%d"));

        Process process = Process.Start("echo hello");
        String output = process.StandardOutput.ReadLine().Trim();
        process.WaitForExit();
        Console.WriteLine("process " + process.ExitCode + " " + output + " " + process.HasExited + " " + Process.GetCurrentProcess().ProcessName + " " + (Process.GetCurrentProcess().Id > 0));

        Console.SetError(new StringWriter());
        Boolean failed = false;
        Debug.Assert(true);
        try
        {
            Debug.Enabled = true;
            Debug.Assert(false, "expected failure");
        }
        catch (AssertionFailedException)
        {
            failed = true;
        }

        Debug.Enabled = false;
        Debug.Assert(false);
        Debug.Enabled = true;
        Console.SetError(null);
        Console.WriteLine("debug " + failed + " " + !Debugger.IsAttached + " " + Debugger.IsAttached);

        Int32 sum = 0, count = 0;
        Progress<Int32> progress = new Progress<Int32>(v => { sum += v; count++; });
        progress.Report(1);
        progress.Report(2);
        IProgress<Int32> reporter = progress;
        reporter.Report(3);
        Console.WriteLine("progress " + 1 + " " + 2 + " " + count + " " + sum);
    }
}
