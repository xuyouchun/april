// The casts of null: to a reference, to a string, to a nullable type.

/* EXPECT

True True True True

*/

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32? n = (Int32?)null;
        String s = (String)null;
        Object o = (Object)null;
        Int32[] a = (Int32[])null;
        Console.WriteLine((n == null) + " " + (s == null) + " " + (o == null) + " " + (a == null));
    }
}
