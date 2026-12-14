// A name of a condition that has constraints of types: `where Rules.Derives<T, Base>` is `where T : Base`; a definition can have conditions of values too.

/* EXPECT

Derived
3

*/

import System;

using System;

class Base { public virtual String Name { get { return "Base"; } } }
class Derived : Base { public override String Name { get { return "Derived"; } } }

static class Rules
{
    public static Void Derives<T, B>() where T : B { }
    public static Void Boxed<T, Int32 N>() where T : Base where N > 0 && N < 10 { }
}

class Holder<T> where Rules.Derives<T, Base>
{
    public T Item;
    public String Show() { return Item.Name; }
}

class Box<T, Int32 N> where Rules.Boxed<T, N>
{
    public Int32 Count { get { return N; } }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Holder<Derived> h = new Holder<Derived>();
        h.Item = new Derived();
        Console.WriteLine(h.Show());
        Box<Derived, 3> b = new Box<Derived, 3>();
        Console.WriteLine(b.Count);
    }
}
