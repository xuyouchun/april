// String is a reference type: an object that is not boxed (is, as, a cast, Object, a generic param of a class, the same reference), null is not "".

/* EXPECT

True True True True
a a True
True False 2 abc
class True Eq True
ref True False
list a 3 True
null True False NRE

*/

import System;

using System;
using System.Utilities;

class Holder<T> where T : class
{
    public T Value;
    public Holder(T value) { Value = value; }
}

class Program
{
    static String Describe<T>(T value) where T : class => (Object)value is String? "class" : "other";

    [EntryPoint]
    public static void Main()
    {
        String s = "abc".Substring(0, 1);
        Object o = s;
        Console.WriteLine((o is String) + " " + (o is Object) + " " + (o as String == "a") + " " + ((String)o == "a"));

        Object n = 5;
        String back = o as String;
        String none = n as String;
        Console.WriteLine(s + " " + back + " " + (none == null));

        Console.WriteLine((s is Object) + " " + (o is Int32) + " " + new Holder<String>("ab").Value.Length + " " + new Holder<String>("abc").Value);

        Console.WriteLine(Describe("t") + " " + (o.Equals("a")) + " " + (new Object[] { "k" }[0].ToString() == "k" ? "Eq" : "no") + " " + ("a" == s));

        Console.WriteLine("ref " + ObjectUtility.ReferenceEquals(o, s) + " " + ObjectUtility.ReferenceEquals(o, "zzz"));

        Object[] items = new Object[] { "a", 3, s };
        Console.WriteLine("list " + items[0] + " " + items[1] + " " + (items[2] == o));

        String nothing = null;
        Object nobject = nothing;
        String error = "none";
        try { Console.WriteLine(nothing.Length); } catch (NullReferenceException e) { error = "NRE"; }
        Console.WriteLine("null " + (nobject == null) + " " + (nothing == "") + " " + error);
    }
}
