/* EXPECT_ERROR do not match the names of its params */
import System;
using System;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Delegate<Int32 result, Int32 a, Int32 b> f = (Int32 a, Int32 b) => a - b;
        Console.WriteLine(f(c: 1, a: 5));
    }
}
