/* EXPECT_ERROR only such a method does */
import System;
using System;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Delegate<Int32, Int32[]> g = (Int32[] a) => ref a[0];
    }
}
