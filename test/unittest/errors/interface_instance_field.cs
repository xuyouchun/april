/* EXPECT_ERROR interfaces cannot contain instance fields */
import System;
using System;
using language csharp;

interface I
{
    Int32 X;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
