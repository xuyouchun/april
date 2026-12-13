// The language dynamic, phase 2: foreach over a dynamic value (an array, a string, an object that has GetEnumerator()), d(args) of a value that is called as a
// function (IDynamicInvoke), and the tests of the type of the value that a dynamic variable holds (is, as, switch).

/* EXPECT

sum 6
item 3
item 4
chars hey
list 5 6
call 7
count 3
member call 8
is int True
is string False
is bind 42
as string abc
as null True
switch int 5
switch string hi
switch other
not null True

*/

import System;

using System;
using System.Collections;
using System.Runtime.Dynamic;
using language dynamic;
using language csharp;

public class Program
{
    static String Kind(dynamic d)
    {
        switch (d)
        {
            case Int32 n: return "int " + n;
            case String s: return "string " + s;
            default: return "other";
        }
    }

    [EntryPoint]
    public static void Main()
    {
        // foreach
        dynamic a = new Int32[] { 1, 2, 3 };
        Int32 sum = 0;
        foreach (Int32 x in a) sum += x;
        Console.WriteLine("sum " + sum);
        foreach (var y in a) { if (y > 1) Console.WriteLine("item " + (y + 1)); }

        dynamic s = "hey";
        String text = "";
        foreach (var c in s) text += c;
        Console.WriteLine("chars " + text);

        List<Int32> l = new List<Int32>();
        l.Add(5);
        l.Add(6);
        dynamic d = l;
        String items = "";
        foreach (Int32 x in d) items += " " + x;
        Console.WriteLine("list" + items);

        // d(args)
        dynamic f = new DynamicFunction(args => args[0]);
        Console.WriteLine("call " + f(7));
        dynamic g = new DynamicFunction(args => args.Length);
        Console.WriteLine("count " + g(1, 2, 3));

        ExpandoObject e = new ExpandoObject();
        e["twice"] = new DynamicFunction(args => (Int32)args[0] * 2);
        dynamic de = e;
        Console.WriteLine("member call " + de.twice(4));

        // is, as
        dynamic v = 42;
        Console.WriteLine("is int " + (v is Int32));
        Console.WriteLine("is string " + (v is String));
        if (v is Int32 n) Console.WriteLine("is bind " + n);

        dynamic t = "abc";
        String as_string = t as String;
        Console.WriteLine("as string " + as_string);
        String as_null = v as String;
        Console.WriteLine("as null " + (as_null == null));

        // switch
        Console.WriteLine("switch " + Kind(5));
        Console.WriteLine("switch " + Kind("hi"));
        Console.WriteLine("switch " + Kind(2.5));
        Console.WriteLine("not null " + (v != null));
    }
}
