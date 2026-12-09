// The language records makes the nodes of the class (not text): the attributes, the modifiers, the generic parameters and their constraints, the parameters, the
// arguments of the base and the members are what the public rules give. A record inside a class, a record class, a readonly record struct.

/* EXPECT

Box { Value = x }
Mark True
Inner { N = 5 } 6
Plain { A = 1 }
Cell { Row = 1, Col = 2 } 3
own Named(7)
2 True

*/

import System;

using language records; using language csharp;
using System;

class MarkAttribute : Attribute { }

[Mark]
record Marked(Int32 X);

public record Box<T>(T Value) where T : class;

record class Plain(Int32 A);

public readonly record struct Cell(Int32 Row, Int32 Col)
{
    public Int32 Sum => Row + Col;
}

record Named(Int32 Id)
{
    public String ToString() { return "own Named(" + Id + ")"; }
}

class Outer
{
    public record Inner(Int32 N);

    public static Inner Make() { return new Inner(5); }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(new Box<String>("x"));
        Console.WriteLine("Mark " + (new Marked(1).X == 1));

        Outer.Inner inner = Outer.Make();
        Console.WriteLine(inner + " " + (inner.N + 1));
        Console.WriteLine(new Plain(1));

        var cell = new Cell(1, 2);
        Console.WriteLine(cell + " " + cell.Sum);

        Console.WriteLine(new Named(7));

        var (a, b) = new Cell(1, 2);
        Console.WriteLine(b + " " + (new Cell(a, b) == cell));
    }
}
