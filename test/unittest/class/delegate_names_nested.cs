// The names and the defaults are in the generic arguments of a type too (like the names of a tuple): a variable that gets an element has them.

/* EXPECT

12
8
3007
5

*/

import System;

using System;
using System.Collections;

class Program
{
    static List<Delegate<Int32 result, Int32 value, Int32 step = 6>> Steps()
    {
        List<Delegate<Int32 result, Int32 value, Int32 step = 6>> list = new List<Delegate<Int32 result, Int32 value, Int32 step = 6>>();
        list.Add((Int32 v, Int32 s) => v * s);
        list.Add((Int32 v, Int32 s) => v + s);
        return list;
    }

    [EntryPoint]
    public static void Main()
    {
        foreach (var step in Steps())
            Console.WriteLine(step(2));

        Delegate<Int32 result, Int32 left, Int32 right = 7>[] items = new Delegate<Int32 result, Int32 left, Int32 right = 7>[1];
        items[0] = (Int32 l, Int32 r) => l * 1000 + r;
        foreach (var item in items)
            Console.WriteLine(item(3));

        var first = Steps()[1];
        Console.WriteLine(first(value: 1, step: 4));
    }
}
