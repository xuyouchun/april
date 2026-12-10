/* EXPECT_ERROR only such a method does */
import System;
using System;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Delegate<ref Int32, Int32[]> g = (Int32[] a) => a[0];
    }
}
