/* EXPECT_ERROR is a public instance method that takes one parameter and returns void */
import System;
using System;
using language csharp;

class A
{
    public static void operator +=(A a, Int32 v) { }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
