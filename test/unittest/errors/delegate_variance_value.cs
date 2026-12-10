/* EXPECT_ERROR cannot implicitly convert type */
import System;
using System;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // The variance is for references: an Int32 is not an Object here.
        Func<Int32> numbers = () => 1;
        Func<Object> objects = numbers;
    }
}
