import System;
import lib;

using System;
using System.Collections;
using lib.Calc;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Machine m = new Machine();
        Console.WriteLine(m.Field(1));
        Console.WriteLine(m.Field(1, c: 9));

        var prop = m.Property;
        Console.WriteLine(prop(20));
        Console.WriteLine(prop(second: 1, first: 20));

        var made = Machine.Make();
        Console.WriteLine(made(1));
        Console.WriteLine(made(y: 4, x: 1));

        Console.WriteLine(Machine.Run((Int32 v, Int32 t) => v * t, 21));

        foreach (var step in Machine.Steps())
            Console.WriteLine(step(2));

        foreach (var item in Machine.Pair())
            Console.WriteLine(item(3));

        Operation op = Machine.Sub();
        Console.WriteLine(op(25));
        Console.WriteLine(op(right: 1, left: 25));
    }
}
