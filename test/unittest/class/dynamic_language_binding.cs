// The language dynamic, phase 3: a call that has a dynamic argument and that no overload takes is chosen when the program runs, by the values of the arguments
// (obj.Twice(d), Calc.Sq(d), Two(d), list.Add(d)). The result is a dynamic value. The binder keeps what the reflection finds for a type and a name.

/* EXPECT

int 42
string abab
double 3
static int 441
static string [ab]
two args ab21
own static 23
own static string ab2
converted 43
list 2
own instance int5
own instance strz
repeat 3
write line 21
no match caught

*/

import System;

using System;
using System.Collections;
using System.Runtime.Dynamic;
using language dynamic;
using language csharp;

public class Calc
{
    public Int32 Twice(Int32 x) { return x * 2; }
    public String Twice(String s) { return s + s; }
    public Double Twice(Double x) { return x * 2; }

    public static Int32 Sq(Int32 x) { return x * x; }
    public static String Sq(String s) { return "[" + s + "]"; }

    public String Pick(Int32 a, String b) { return b + a; }
}

public class Program
{
    String Mine(Int32 a) { return "int" + a; }
    String Mine(String a) { return "str" + a; }

    static Int32 Two(Int32 a) { return a + 2; }
    static String Two(String a) { return a + "2"; }

    void Run()
    {
        dynamic i = 5;
        dynamic s = "z";
        Console.WriteLine("own instance " + Mine(i));
        Console.WriteLine("own instance " + Mine(s));
    }

    [EntryPoint]
    public static void Main()
    {
        dynamic d = 21;
        dynamic s = "ab";
        dynamic x = 1.5;
        Calc c = new Calc();

        Console.WriteLine("int " + c.Twice(d));
        Console.WriteLine("string " + c.Twice(s));
        Console.WriteLine("double " + c.Twice(x));
        Console.WriteLine("static int " + Calc.Sq(d));
        Console.WriteLine("static string " + Calc.Sq(s));
        Console.WriteLine("two args " + c.Pick(d, s));
        Console.WriteLine("own static " + Two(d));
        Console.WriteLine("own static string " + Two(s));

        Int32 n = c.Twice(d);
        Console.WriteLine("converted " + (n + 1));

        List<Int32> list = new List<Int32>();
        list.Add(d);
        list.Add(7);
        Console.WriteLine("list " + list.Count);

        new Program().Run();

        // The same site again: the lookup of the reflection is kept.
        Int32 total = 0;
        for (Int32 k = 0; k < 3; k++)
        {
            dynamic v = k + 1;
            total += (Int32)c.Twice(v) / 2;
        }
        Console.WriteLine("repeat " + (total - 3));

        // A dynamic argument keeps the overload of Object when a method has one (WriteLine of the value).
        Console.WriteLine("write line " + d);

        dynamic bad = new Calc();
        try { c.Twice(bad); Console.WriteLine("no"); }
        catch (Exception) { Console.WriteLine("no match caught"); }
    }
}
