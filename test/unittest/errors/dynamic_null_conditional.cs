/* EXPECT_ERROR which cannot be null */
import System;
using System;
using System.Dynamic;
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
