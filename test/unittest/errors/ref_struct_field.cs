/* EXPECT_ERROR only a ref struct has a field of such a type */
import System;
using System;
using language csharp;

ref struct Window
{
    public Int32 Start;
}

class Holder
{
    public Window W;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
