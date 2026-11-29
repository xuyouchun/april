// The initial values of an inline array: a local variable and a field of a class (the items that are not given are zero); too many
// values are an OutOfRangeException.

/* EXPECT

10 30 0 5 255 2
4 1.5 0
too many

*/

import System;
using System;

class Config
{
    public Int32 Id;
    public UInt8 Key[4] = { 1, 2, 3, 4 };
    public Double Scale[3] = { 0.5, 1.5 };
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 a[5] = { 10, 20, 30 };
        UInt8 b[3] = { 255, 1, 2 };
        Console.WriteLine(a[0] + " " + a[2] + " " + a[3] + " " + a.Length + " " + b[0] + " " + b[2]);

        Config c = new Config();
        Console.WriteLine(c.Key[3] + " " + c.Scale[1] + " " + c.Scale[2]);

        try
        {
            Int32 t[2] = { 1, 2, 3 };
        }
        catch (OutOfRangeException)
        {
            Console.WriteLine("too many");
        }
    }
}
