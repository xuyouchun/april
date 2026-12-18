/* EXPECT_ERROR AP5344.*is a type, not a value */
/* EXPECT_CODE AP5344 */

// (Double)-x is not a cast: Double is not a keyword, so it is the subtraction of x from the type. It was compiled to a
// subtraction with one operand (the verifier found it in Single.RootN); the cast of a negative value is (Double)(-x).

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Single x = 8;
        Double d = (Double)-x;
        Console.WriteLine(d);
    }
}
