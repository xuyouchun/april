/* EXPECT_ERROR Missing */
import System;
using System;
using language extensions; using language csharp;

static class E
{
    extension(String s)
    {
        public Int32 Len => s.Length;
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("abc".Missing);
    }
}
