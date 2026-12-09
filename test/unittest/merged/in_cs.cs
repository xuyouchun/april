// A file .cs says its languages at its head too.

import System;

using System;
using language c;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 x = 3;
        Int32* p = &x;
        Console.WriteLine(*p * 2);
    }
}
