// The entry point may have the params String[] args and the result Int32 (the exit code); Environment.GetCommandLineArgs() has the
// name of the program first, then the arguments. A test has no arguments.

/* EXPECT

args 0
words 1
exit code 0

*/

import System;

using System;

class Program
{
    [EntryPoint]
    public static Int32 Main(String[] args)
    {
        Console.WriteLine("args " + args.Length);
        Console.WriteLine("words " + Environment.GetCommandLineArgs().Length);
        Console.WriteLine("exit code " + Environment.ExitCode);
        return 0;
    }
}
