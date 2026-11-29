// A class that is not generic derives from an instance of a generic class (U : G<String>): the virtual methods that G declares and that U
// overrides, and the ones that G has and calls (Via, Call), run for the instance (the call returns T: a String, an Int32 as an object).

/* EXPECT

got 1 | via got 1 | got 2 | U
42 | via 42 | 42 | G
got 3 | True False True

*/

import System;

using System;
using System.Reflection;

abstract class G<T>
{
    public abstract T Get(Object o);

    public virtual String Name() { return "G"; }

    public Object? Call(Object o) { return (Object?)Get(o); }

    public String Via(Object o) { return "via " + Get(o); }

    public Boolean Is(Type t) { return t.Equals(typeof(T)); }
}

class U : G<String>
{
    public override String Get(Object o) { return "got " + o; }

    public override String Name() { return "U"; }
}

class N : G<Int32>
{
    public override Int32 Get(Object o) { return 40 + (Int32)o; }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        U u = new U();
        Console.WriteLine(u.Get(1) + " | " + u.Via(1) + " | " + u.Call(2) + " | " + u.Name());
        N n = new N();
        Console.WriteLine(n.Get(2) + " | " + n.Via(2) + " | " + n.Call(2) + " | " + n.Name());
        G<String> g = u;
        Console.WriteLine(g.Get(3) + " | " + g.Is(typeof(String)) + " " + u.Is(typeof(Int32)) + " " + n.Is(typeof(Int32)));
    }
}
