/* EXPECT_ERROR (unexpected token|expected) */
/* EXPECT_NOT format error \[ */

// The elements that follow an error that cannot be repaired are deleted one by one: the compiler tells the errors, and never ends with
// an exception ("format error [analyze_tree.cpp:...]" and a call stack). The first repair used to leave the unexpected element in place.

import System;

using System;
using language csharp;

public class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 Id<T>(Int32 a, ) { return a; }
        Console.WriteLine(Id<Int32>(5));
    }
}
