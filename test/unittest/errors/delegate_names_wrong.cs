/* EXPECT_ERROR do not match the names of its params */
import System;
using System;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // Func<..> has the names arg1, arg2, ...: other names do not match.
        Func<Int32, Int32, Int32> f = (Int32 a, Int32 b) => a - b;
        Console.WriteLine(f(b: 1, a: 5));
    }
}
