// Tuples are compared with == and !=; the members of an anonymous type keep their names through LINQ.

/* EXPECT

True
False
True
False
Ann 20
Bob 30
2
Ann
Bob

*/

import System;

using System;
using System.Collections;
using System.Linq;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var t1 = (1, "a");
        var t2 = (1, "a");
        var t3 = (2, "a");

        Console.WriteLine(t1 == t2);
        Console.WriteLine(t1 == t3);
        Console.WriteLine(t1 != t3);
        Console.WriteLine(t1 != t2);

        List<String> names = new List<String> { "Ann", "Bob" };
        var people = names.Select(n => new { Name = n, Age = n == "Ann"? 20 : 30 });

        foreach (var p in people)
            Console.WriteLine(p.Name + " " + p.Age);

        var older = people.Where(p => p.Age > 10).ToList();
        Console.WriteLine(older.Count);

        foreach (var p in older.OrderBy(p => p.Name))
            Console.WriteLine(p.Name);
    }
}
