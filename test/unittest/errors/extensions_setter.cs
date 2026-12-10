/* EXPECT_ERROR a setter is not supported in an extension block */
import System;
using System;
using language extensions; using language csharp;

static class E
{
    extension(String s)
    {
        public Int32 Len { get => s.Length; set { } }
    }
}

class Program
{
    [EntryPoint]
    public static void Main() { }
}
