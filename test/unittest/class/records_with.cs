// Records: `with` copies a record and sets some of its properties, and a record is deconstructed by its Deconstruct (as any type that has the method).

/* EXPECT

Point { X = 1, Y = 2 }
Point { X = 5, Y = 2 }
Student { Name = ann, Age = 21, School = CMU }
Student { Name = ann, Age = 20, School = MIT }
1 2
ann 20 MIT
3 4
Cell { Row = 4, Col = 2 }

*/

import System;

using System;
using language modern; using language csharp;

record Point(Int32 X, Int32 Y);

record Person(String Name, Int32 Age);

record Student(String Name, Int32 Age, String School) : Person(Name, Age);

record struct Cell(Int32 Row, Int32 Col);

class Pair
{
    public Int32 A;
    public Int32 B;

    public Void Deconstruct(out Int32 a, out Int32 b)
    {
        a = A;
        b = B;
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Point p = new Point(1, 2);
        Point q = p with { X = 5 };
        Console.WriteLine(p);
        Console.WriteLine(q);

        Student s = new Student("ann", 20, "MIT");
        Student t = s with { School = "CMU", Age = 21 };
        Console.WriteLine(t);
        Console.WriteLine(s);

        var (a, b) = p;
        Console.WriteLine(a + " " + b);

        var (name, age, school) = s;
        Console.WriteLine(name + " " + age + " " + school);

        Pair pair = new Pair();
        pair.A = 3;
        pair.B = 4;
        var (x, y) = pair;
        Console.WriteLine(x + " " + y);

        Cell cell = new Cell(1, 2);
        Console.WriteLine(cell with { Row = 4 });
    }
}
