// `value is T` and `value as T` of a generic param: the object that the value is (a reference, or the box of a number); a variable, a field and
// the value that a call returns (it crashed: the value was not made an object).

/* EXPECT

int string other
no t
string int other
string other

*/

import System;
using System;
class Box<T> { public T V; public Box(T v) { V = v; } public String Is() => V is String? "string" : (V is Int32? "int" : "other"); }
class Program
{
    static String Describe<T>(T value) => value is String? "string" : (value is Int32? "int" : "other");
    static String As<T>(T value) { String s = value as String; return s == null? "no" : s; }
    static T Get<T>(T v) => v;
    static String FromCall<T>(T v) => Get(v) is String? "string" : "other";
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Describe(5) + " " + Describe("t") + " " + Describe(2.5));
        Console.WriteLine(As(5) + " " + As("t"));
        Console.WriteLine(new Box<String>("a").Is() + " " + new Box<Int32>(3).Is() + " " + new Box<Double>(1.5).Is());
        Console.WriteLine(FromCall("a") + " " + FromCall(4));
    }
}
