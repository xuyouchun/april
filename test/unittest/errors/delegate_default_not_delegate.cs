/* EXPECT_ERROR only the params of a delegate type */
import System;
using System;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Tuple<Int32 a, Int32 b = 2> t = new Tuple<Int32, Int32>(1, 2);
    }
}
