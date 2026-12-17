// A program that has no method with EntryPoint: its Main is the entry point (private, with the args and the exit code too). The attribute that
// the author writes is not needed, and the other attributes of Main stay.

/* EXPECT

default main 0

*/

using System;

class Program
{
    [Obsolete]
    static Int32 Main(String[] args)
    {
        Console.WriteLine("default main " + args.Length);
        return 0;
    }
}
