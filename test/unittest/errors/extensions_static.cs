/* EXPECT_ERROR a static member is not supported in an extension block */
import System;
using System;
using language extensions; using language csharp;

static class E
{
    extension(String s)
    {
        public static String Make() => "x";
    }
}

class Program
{
    [EntryPoint]
    public static void Main() { }
}
