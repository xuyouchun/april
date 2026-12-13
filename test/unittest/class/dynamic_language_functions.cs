// The language dynamic, phase 5: new Foo(d) with a dynamic argument (the constructor is found when the program runs), delegates as dynamic values (a function that
// is called by d(1, 2), a member of an ExpandoObject that is called by d.f(1)), and the order of strings.

/* EXPECT

new int 21i
new string 0x
new dynamic 21
func 5
hi bob
action0 ran
member 42
member action seen 7
string less True
string greater False
string equal True
new no match caught

*/

import System;

using System;
using System.Runtime.Dynamic;
using language dynamic;
using language csharp;

public class Foo
{
    public Int32 A;
    public String S;

    public Foo(Int32 a) { A = a; S = "i"; }
    public Foo(String s) { A = 0; S = s; }
}

public class Program
{
    static String seen = "";

    static void Ran() { Console.WriteLine("action0 ran"); }
    static void See(Int32 value) { seen = "seen " + value; }

    [EntryPoint]
    public static void Main()
    {
        dynamic d = 21;
        dynamic s = "x";

        Foo f = new Foo(d);
        Console.WriteLine("new int " + f.A + f.S);
        Foo g = new Foo(s);
        Console.WriteLine("new string " + g.A + g.S);
        dynamic h = new Foo(d);
        Console.WriteLine("new dynamic " + h.A);

        // Delegates.
        Func<Int32, Int32, Int32> add_function = (a, b) => a + b;
        dynamic add = add_function;
        Console.WriteLine("func " + add(2, 3));

        Action<String> hello_action = t => Console.WriteLine("hi " + t);
        dynamic hello = hello_action;
        hello("bob");

        Action run_action = Ran;
        dynamic run = run_action;
        run();

        ExpandoObject e = new ExpandoObject();
        dynamic de = e;
        Func<Int32, Int32> twice_function = x => x * 2;
        de.twice = twice_function;
        Console.WriteLine("member " + de.twice(d));

        Action<Int32> see_action = See;
        de.see = see_action;
        de.see(7);
        Console.WriteLine("member action " + seen);

        // Strings are ordered.
        Console.WriteLine("string less " + (s < "y"));
        Console.WriteLine("string greater " + (s > "y"));
        dynamic z = "b";
        Console.WriteLine("string equal " + (z >= "b"));

        dynamic bad = new Program();
        try { Foo no = new Foo(bad); Console.WriteLine("no"); }
        catch (Exception) { Console.WriteLine("new no match caught"); }
    }
}
