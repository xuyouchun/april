// A value of a generic param (T) returned from a method that returns Object (or a reference type): the object it is
// (a boxed value, or the reference), for a field, a param, a local, the result of a call, default(T), a property and a lambda.

/* EXPECT

5
x
7
8
9
0
3
12
getter
lambda

*/

import System;

using System;
using language csharp;

struct P
{
    public Int32 V;
    public P(Int32 v) { V = v; }
}

class Box<T>
{
    public T Value;
    public Box(T v) { Value = v; }

    public T Val() { return Value; }
    public Object Field() { return Value; }
    public Object ThisField() { return this.Value; }
    public Object Call() { return Val(); }
    public Object Cast() { return (Object)Val(); }
    public Object Local() { T t = Value; return t; }
    public Object Default() { return default(T); }
    public static Object Param<U>(U u) { return u; }
    public Object Prop { get { return Value; } }
    public Object Lambda() { Func<Object> f = () => Value; return f(); }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Box<Int32> b = new Box<Int32>(5);
        Console.WriteLine(b.Field());
        Console.WriteLine(new Box<String>("x").Call());
        Console.WriteLine(new Box<Int32>(7).ThisField());
        Console.WriteLine(new Box<Int32>(8).Local());
        Console.WriteLine(Box<Int32>.Param(9));
        Console.WriteLine(new Box<Int32>(1).Default());
        P p = (P)new Box<P>(new P(3)).Field();
        Console.WriteLine(p.V);
        Console.WriteLine(new Box<Int32>(12).Cast());
        Console.WriteLine(new Box<String>("getter").Prop);
        Console.WriteLine(new Box<String>("lambda").Lambda());
    }
}
