// A call of a function of C that waits does not stop the other threads of the program (the interpreter gives back the lock of the runtime
// while the function runs; the JIT does not hold it).

/* EXPECT

other threads ran
done

*/

import System;

using System;
using System.Threading;
using System.Runtime.InteropServices;

class H
{
    [DllImport("ffi_helper")] public static extern void ffi_wait(Int32 milliseconds);
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 ticks = 0;
        Thread t = new Thread(() => { for (Int32 i = 0; i < 20; i++) { Thread.Sleep(50); ticks++; } });
        t.Start();

        H.ffi_wait(1200);

        Console.WriteLine(ticks >= 10? "other threads ran" : "other threads were blocked " + ticks);
        t.Join();
        Console.WriteLine("done");
    }
}
