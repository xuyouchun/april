// A file of the project: its languages are the package "everything" (the syntax of c), and it has no `using System;`: the project says it.

import System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 x = 1;
        Int32* p = &x;
        *p = 41;
        Console.WriteLine(x + 1);
    }
}
