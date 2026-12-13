/* EXPECT_ERROR is not supported on a dynamic value */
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
        d.Get<Int32>();
    }
}
