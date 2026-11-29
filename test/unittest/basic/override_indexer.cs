// An indexer can be virtual, abstract and overridden, base[i] calls the one of the base class, and two indexers that differ by the params are
// two members (the indexers were not found by the name when a type was made of them: an override had no member to override).

/* EXPECT

get 4 6 22
set A3=9 A3=9 B3=9
base 6
abstract 12 x-3
two 8 s:ab
via interface 3 30

*/

import System;

using System;

class Cell
{
    public String Log = "";

    public virtual Int32 this[Int32 i]
    {
        get { return i + 1; }
        set { Log += "A" + i + "=" + value + " "; }
    }
}

class Doubled : Cell
{
    public override Int32 this[Int32 i]
    {
        get { return base[i] * 2; }
        set { base[i] = value; Log += "B" + i + "=" + value; }
    }
}

abstract class Shape
{
    public abstract Int32 this[Int32 i] { get; }

    public abstract String this[String key] { get; }
}

class Square : Shape
{
    public override Int32 this[Int32 i] { get { return i * 4; } }

    public override String this[String key] { get { return key + "-3"; } }
}

class Two
{
    public virtual Int32 this[Int32 i] { get { return i * 2; } }

    public virtual String this[String s] { get { return "s:" + s; } }
}

class TwoPlus : Two
{
    public override Int32 this[Int32 i] { get { return base[i] + 4; } }
}

interface IGet
{
    Int32 this[Int32 i] { get; }
}

class Triple : IGet
{
    public Int32 this[Int32 i] { get { return i * 3; } }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Cell a = new Cell();
        Cell b = new Doubled();
        Console.WriteLine("get " + a[3] + " " + b[2] + " " + (b[9] + b[0]));

        a[3] = 9;
        b[3] = 9;
        Console.WriteLine("set " + a.Log.Trim() + " " + b.Log.Trim());
        Console.WriteLine("base " + new Doubled()[2] + "");
        Shape s = new Square();
        Console.WriteLine("abstract " + s[3] + " " + s["x"]);
        Two t = new TwoPlus();
        Console.WriteLine("two " + t[2] + " " + t["ab"]);
        IGet g = new Triple();
        Console.WriteLine("via interface " + g[1] + " " + g[10]);
    }
}
