/* EXPECT_ERROR has no names of its params */
import System;
using System;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // Func<..> that is written without the names of its params has none.
        Func<Int32, Int32, Int32> f = (Int32 a, Int32 b) => a - b;
        Console.WriteLine(f(b: 1, a: 5));
    }
}
