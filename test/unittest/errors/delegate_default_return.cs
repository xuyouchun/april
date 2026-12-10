/* EXPECT_ERROR the return type of a delegate type has no default value */
import System;
using System;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Delegate<Int32 result = 1, Int32 a> f = (Int32 a) => a;
    }
}
