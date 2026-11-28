// A FileStream that was not closed is closed when it is collected (the file can be deleted then); a class can have a destructor and a
// constructor without params.

/* EXPECT

written 3
deleted True
destructor 1

*/

import System;

using System;
using System.IO;

class Both
{
    public static Int32 Runs;

    public Both() { }

    public ~Both()
    {
        Runs++;
    }
}

class Program
{
    static Void Leak(String path)
    {
        FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write);
        stream.Write(new UInt8[] { 1, 2, 3 }, 0, 3);
        stream.Flush();
    }

    static Void MakeBoth()
    {
        new Both();
    }

    [EntryPoint]
    public static void Main()
    {
        String path = Path.Combine(Directory.GetCurrentDirectory(), "finalizers_io_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp");

        Leak(path);
        Console.WriteLine("written " + new FileInfo(path).Length);

        // The stream is not reachable now: the collector closes it, and the file can be deleted.
        for (Int32 k = 0; k < 5 && File.Exists(path); k++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();

            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
            }
        }

        Console.WriteLine("deleted " + !File.Exists(path));

        for (Int32 k = 0; k < 50; k++)
            MakeBoth();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        Console.WriteLine("destructor " + (Both.Runs > 0? 1 : 0));
    }
}
