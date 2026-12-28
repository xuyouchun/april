/* EXPECT
1 1
2 11
3 12
4 13
5 14
*/

import System;

using System;
using System.Collections;

class Base { }

class Sub : Base
{
    public Int32 n;
    public void Hit() { n++; }
    public virtual Int32 Two() { n += 10; return 2; }
}

// A call that is a statement, on the result of a cast of an indexer: ((T)list[i]).F(); the value of the indexer is the object of the call, it is not dropped.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        List<Base> items = new List<Base>();
        Sub s = new Sub();
        items.Add(new Base());
        items.Add(s);
        ((Sub)items[1]).Hit();
        Console.WriteLine("1 " + s.n);
        ((Sub)items[1]).Two();
        Console.WriteLine("2 " + s.n);
        (items[1] as Sub)!.Hit();
        Console.WriteLine("3 " + (s.n));
        Base[] array = new Base[] { s };
        ((Sub)array[0]).Hit();
        Console.WriteLine("4 " + s.n);
        (((Sub)items[1])).Hit();
        Console.WriteLine("5 " + s.n);
    }
}
