// The destructors of the classes that are generic (Box<T>), of the ones that derive from a generic class (Child : Box<Int32>),
// and of the generic classes that derive from another one (Wide<T> : Box<T>): the destructor of the class runs, then the ones of its
// base classes, with the fields of the instance (the type of a field can be the param of the type). The collector looks at the
// stacks without knowing what a word is: an object can stay alive because of a stale word, so the checks leave a margin.

/* EXPECT

box int True
box string True
sum True
suppressed 0
child True
chain True
two params True

*/

import System;

using System;

class Box<T>
{
    public static Int32 Count;
    public static Int64 Sum;
    public T Value;

    public ~Box()
    {
        Count++;
    }
}

class Money : Box<Int32>
{
    public static Int32 Own;

    public ~Money()
    {
        Own++;
        Sum += Value;
    }
}

class Wide<T> : Box<T>
{
    public static String Log;

    public ~Wide()
    {
        Log = Log + "W";
    }
}

class Narrow : Wide<Int64>
{
    public ~Narrow()
    {
        Wide<Int64>.Log = Wide<Int64>.Log + "N";
    }
}

class Pair<A, B>
{
    public static Int32 Count;
    public A First;
    public B Second;

    public ~Pair()
    {
        Count++;
    }
}

class Quiet<T>
{
    public static Int32 Count;

    public ~Quiet()
    {
        Count++;
    }
}

class Program
{
    static Int32 MakeInt(Int32 n)
    {
        for (Int32 i = 0; i < n; i++)
        {
            Box<Int32> b = new Box<Int32>();
            b.Value = i;
        }

        return n;
    }

    static Int32 MakeString(Int32 n)
    {
        for (Int32 i = 0; i < n; i++)
        {
            Box<String> b = new Box<String>();
            b.Value = "text" + i;
        }

        return n;
    }

    static Int32 MakeMoney(Int32 n)
    {
        for (Int32 i = 1; i <= n; i++)
        {
            Money m = new Money();
            m.Value = i;
        }

        return n;
    }

    static Int32 MakeNarrow(Int32 n)
    {
        for (Int32 i = 0; i < n; i++)
        {
            Narrow w = new Narrow();
        }

        return n;
    }

    static Int32 MakePairs(Int32 n)
    {
        for (Int32 i = 0; i < n; i++)
        {
            Pair<String, Int32> p = new Pair<String, Int32>();
            p.First = "x" + i;
            p.Second = i;
        }

        return n;
    }

    static Int32 MakeQuiet(Int32 n)
    {
        for (Int32 i = 0; i < n; i++)
        {
            Quiet<Int32> q = new Quiet<Int32>();
            GC.SuppressFinalize(q);
        }

        return n;
    }

    // Collects until the counter has what is wanted (a few rounds: a stale word can keep an object).
    static void Settle(Int32 rounds)
    {
        for (Int32 round = 0; round < rounds; round++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    [EntryPoint]
    public static void Main()
    {
        // A generic class: the instances of Box<Int32> and of Box<String>.
        MakeInt(10);
        Settle(4);
        Console.WriteLine("box int " + (Box<Int32>.Count >= 9));

        Int32 before = Box<String>.Count;
        MakeString(10);
        Settle(4);
        Console.WriteLine("box string " + (Box<String>.Count - before >= 9));

        // A class that derives from a generic class: its destructor reads a field of the instance, then the base one runs.
        MakeMoney(10);
        Settle(4);
        Console.WriteLine("sum " + (Money.Own >= 9 && Box<Int32>.Sum >= 45 && Box<Int32>.Sum <= 55 && Box<Int32>.Count >= 19));

        // A destructor that is suppressed does not run.
        MakeQuiet(10);
        Settle(3);
        Console.WriteLine("suppressed " + Quiet<Int32>.Count);

        Console.WriteLine("child " + (Money.Own >= 9));

        // The destructor of the class, then the ones of its base classes (Narrow, Wide<Int64>, Box<Int64>).
        MakeNarrow(6);
        Settle(5);
        String log = Wide<Int64>.Log;
        if (log == null)
            log = "";

        Boolean chain = log.Length >= 8 && log.Length % 2 == 0;
        for (Int32 k = 0; chain && k < log.Length; k += 2)
            chain = log[k] == 'N' && log[k + 1] == 'W';

        Console.WriteLine("chain " + chain);

        // Two params.
        MakePairs(10);
        Settle(4);
        Console.WriteLine("two params " + (Pair<String, Int32>.Count >= 8));
    }
}
