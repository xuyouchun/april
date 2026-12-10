// The members of an extension block of another assembly: found by the marks of the assembly and of its classes (the application is written in cs alone).

import System;
import extlib;

using System;
using extlib;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("hi".Shout());
        Console.WriteLine("four".Size);

        Int32 four = 4;
        Console.WriteLine(four.Twice());
        Console.WriteLine(Plain.Twice(four));
    }
}
