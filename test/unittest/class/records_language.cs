// The language records: record Point(Int32 X, Int32 Y); is a class that has the properties, a constructor, Deconstruct, Equals, GetHashCode, ToString and ==.

/* EXPECT

Point { X = 1, Y = 2 }
1 2
True
False
True
True
True
False
Pair { A = a, B = 3 }
7
Item { Name = pen, Price = 5 }
Total 12
Box { Value = 5 }
True
Counter { N = 0 }
3
struct True False
Empty { }

*/

import System;

using System;
using language csharp; using language records;

record Point(Int32 X, Int32 Y);

record Pair<A, B>(A A_, B B_);

record Item(String Name, Int32 Price = 5)
{
    public Int32 Double => Price * 2;

    public static Item Cheap(String name) => new Item(name);
}

public sealed record Box<T>(T Value);

record Counter(Int32 N)
{
    public Counter Next() => new Counter(N + 1);
}

record struct Cell(Int32 Row, Int32 Col);

record Empty;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Point p = new Point(1, 2);
        Console.WriteLine(p);

        Int32 x, y;
        p.Deconstruct(out x, out y);
        Console.WriteLine(x + " " + y);

        Point q = new Point(1, 2);
        Console.WriteLine(p.Equals(q));
        Console.WriteLine(p.Equals(new Point(2, 1)));
        Console.WriteLine(p == q);
        Console.WriteLine(p.GetHashCode() == q.GetHashCode());
        Console.WriteLine(p != new Point(1, 3));
        Console.WriteLine(p == null);

        Pair<String, Int32> pair = new Pair<String, Int32>("a", 3);
        Console.WriteLine(pair.ToString().Replace("A_", "A").Replace("B_", "B"));

        Console.WriteLine(new Item("pen").Double - 3);
        Item item = Item.Cheap("pen");
        Console.WriteLine(item);
        Console.WriteLine("Total " + (item.Price + new Item("ink", 7).Price));

        Console.WriteLine(new Box<Int32>(5));
        Console.WriteLine(new Box<Int32>(5) == new Box<Int32>(5));

        Counter c = new Counter(0);
        Console.WriteLine(c);
        Console.WriteLine(c.Next().Next().Next().N);

        Cell a = new Cell(1, 2);
        Cell b = new Cell(1, 2);
        Cell d = new Cell(2, 2);
        Console.WriteLine("struct " + (a == b) + " " + (a == d));

        Console.WriteLine(new Empty());
    }
}
