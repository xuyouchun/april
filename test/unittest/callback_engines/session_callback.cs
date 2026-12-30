// The compiler of an editor (april_session_run) makes an interpreter of its own in the process; the callbacks of C that the program made before still run in the engine that made
// them (the interpreter of the compiler has its own table of callbacks, and the same numbers of them).
import System;
import System.Forms;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Forms;
using System.Forms.Platform;

class Program
{
    [DllImport("april_cli", EntryPoint = "april_session_run")] private static extern String NativeRun(String request);

    [DllImport("kernel32", EntryPoint = "SetDllDirectoryW", CharSet = CharSet.Utf16)] private static extern int SetDllDirectory(String path);

    [EntryPoint]
    public static void Main(String[] args)
    {
        Application.Initialize("live", "null");
        Int32 n = 0;
        Host.LiveStep = () => { n++; };
        Host.TestRunLive();
        Console.WriteLine("before " + n);
        Environment.SetEnvironmentVariable("APRIL_LIB_PATH", args[1]);
        
        Console.WriteLine("calling");
        String r = NativeRun("" + (Char)1 + "0" + (Char)1 + "check" + (Char)1 + args[0]);
        Host.TestRunLive();
        Console.WriteLine("after " + n);
    }
}
