// A local that a lambda passes as `ref` (Interlocked.Add(ref x, ..)) is written: it is shared with the method (a cell), not copied.

/* EXPECT

ref Int32 11
ref Int64 11
plain 11
increment 2
method sees 7

*/

import System;

using System;
using System.Threading;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 a = 0;
        Delegate<Void, Int32> f = x => { Interlocked.Add(ref a, x); };
        f(5); f(6);
        Console.WriteLine("ref Int32 " + a);

        Int64 b = 0;
        Delegate<Void, Int32> g = x => { Interlocked.Add(ref b, x); };
        g(5); g(6);
        Console.WriteLine("ref Int64 " + b);

        Int32 c = 0;
        Delegate<Void, Int32> h = x => { c += x; };
        h(5); h(6);
        Console.WriteLine("plain " + c);

        Int32 d = 0;
        Delegate<Void> k = () => { Interlocked.Increment(ref d); };
        k(); k();
        Console.WriteLine("increment " + d);

        // the method itself writes it too
        Int32 e = 2;
        Delegate<Void, Int32> m = x => { Interlocked.Add(ref e, x); };
        m(5);
        Console.WriteLine("method sees " + e);
    }
}
