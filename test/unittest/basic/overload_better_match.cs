// An overload that takes the arguments better than the others is the one that is called: a param that is the type of the argument is better than
// one that the argument is converted to (String and a Node that is made of a String), and a param that converts to the other is better (Int32 to
// Int64 and Double: Int64). Neither of them better: the call is still ambiguous.

/* EXPECT

string string node
string string node
long long double

*/

import System;

using System;

class Node
{
    public static implicit operator Node(String s) { return new Node(); }
}

class S
{
    public static String F(String json, Object? o) { return "string"; }
    public static String F(Node n, Object? o) { return "node"; }

    public static String G<T>(String json, Object? o) { return "string"; }
    public static String G<T>(Node n, Object? o) { return "node"; }

    public static String H(Int64 x, Object? o) { return "long"; }
    public static String H(Double x, Object? o) { return "double"; }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(S.F("x", null) + " " + S.F("x", 1) + " " + S.F(new Node(), 1));
        Console.WriteLine(S.G<Int32>("x", null) + " " + S.G<Int32>("x", 1) + " " + S.G<Int32>(new Node(), "s"));
        Console.WriteLine(S.H(5, null) + " " + S.H(5, 1) + " " + S.H(2.5, 1));
    }
}
