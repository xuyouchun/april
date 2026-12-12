/* EXPECT_ERROR An object reference is required for the non-static member */

import System; using language csharp;
using System;
class Program
{
    Int32 field = 3;
    void Run()
    {
        T Get<T>(T x) { Console.WriteLine(field); return x; }
        Get(1);
    }
    [EntryPoint]
    public static void Main() { new Program().Run(); }
}
