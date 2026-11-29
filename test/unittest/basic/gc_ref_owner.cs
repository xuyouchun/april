// The object that a method that returns ref gave the address of a field of is alive while the address is used (the address is kept in a
// variable of the method, and the collector reads the stack as words).

/* EXPECT

lost 0

*/

import System;

using System;

class Owner
{
    public static Int32 Current;
    public static Int32 Lost;
    public Int32 Id;
    public String S;

    public ~Owner()
    {
        if (Id == Current)
            Lost++;
    }
}

class Trash { public String S; }

class Program
{
    static ref String Get(Int32 k)
    {
        Owner o = new Owner();
        o.Id = k;
        Owner.Current = k;
        return ref o.S;
    }

    static String Churn()
    {
        for (Int32 i = 0; i < 200; i++)
        {
            Trash t = new Trash();
            t.S = "t" + i;
        }

        GC.Collect();
        GC.WaitForPendingFinalizers();
        return "done";
    }

    [EntryPoint]
    public static void Main()
    {
        for (Int32 k = 1; k <= 100; k++)
            Get(k) = Churn();

        Console.WriteLine("lost " + Owner.Lost);
    }
}
