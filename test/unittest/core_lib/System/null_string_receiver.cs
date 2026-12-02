// A string that is null is not an object: calling a member of it raises NullReferenceException (the interpreter, the JIT and the native programs agree), as in C#.
// A null string as an argument is nothing: the concatenation, String.Format, String.Concat and ==, != take it as the empty string, null is not "".

/* EXPECT

length NRE NRE
methods NRE NRE NRE NRE NRE NRE
concat [] [x] [x] [x]
format [] [a-]
compare True False False
array True True
static True True False

*/

import System;

using System;

class Program
{
    static String Nothing() => null;

    static String Probe(Func<Object> f)
    {
        try { f(); return "ok"; }
        catch (NullReferenceException) { return "NRE"; }
    }

    [EntryPoint]
    public static void Main()
    {
        String s = null;
        Console.WriteLine("length " + Probe(() => s.Length) + " " + Probe(() => Nothing().Length));

        Console.WriteLine("methods " + Probe(() => s.StartsWith("")) + " " + Probe(() => s.EndsWith("")) + " " + Probe(() => s.IndexOf("a"))
            + " " + Probe(() => s.ToUpper()) + " " + Probe(() => s.Trim()) + " " + Probe(() => s.Substring(0)));

        String x = "x";
        Console.WriteLine("concat [" + s + "] [" + s + x + "] [" + x + s + "] [" + String.Concat(s, x) + "]");

        Console.WriteLine("format [" + String.Format("{0}", s) + "] [" + String.Format("{0}-{1}", "a", s) + "]");

        Console.WriteLine("compare " + (s == null) + " " + (s == "x") + " " + (s == ""));

        String[] items = new String[2];
        Console.WriteLine("array " + (items[0] == null) + " " + (items[1] == s));

        Console.WriteLine("static " + String.IsNullOrEmpty(s) + " " + (s == null) + " " + (s == ""));
    }
}
