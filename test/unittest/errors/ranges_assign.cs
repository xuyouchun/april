/* EXPECT_ERROR a range cannot be assigned */
import System;
using System;
using language csharp; using language ranges;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32[] a = new Int32[] { 1, 2, 3 };
        a[1..2] = new Int32[] { 5 };
    }
}
