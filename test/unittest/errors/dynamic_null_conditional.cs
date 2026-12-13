/* EXPECT_ERROR which cannot be null */
import System;
using System;
using System.Runtime.Dynamic;
using language dynamic; using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        dynamic d = new ExpandoObject();
        Console.WriteLine(d?.Name);
    }
}
