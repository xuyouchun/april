// The language patterns, list patterns: [1, 2], [1, .., 5], [var first, _], [], on an array, a list and a string.

/* EXPECT

three
starts-1-ends-5
first=10 last=30
empty
other
True
False
True
False
two-a
first-a
True
False
rest=2
rest=1
mid
no
bc

*/

import System;

using System;
using System.Collections;
using language csharp; using language patterns;

class Program
{
    static String Shape(Int32[] a)
    {
        return a switch
        {
            [] => "empty",
            [1, 2, 3] => "three",
            [1, .., 5] => "starts-1-ends-5",
            [var first, .., var last] => "first=" + first + " last=" + last,
            _ => "other",
        };
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Shape(new Int32[] { 1, 2, 3 }));
        Console.WriteLine(Shape(new Int32[] { 1, 9, 9, 5 }));
        Console.WriteLine(Shape(new Int32[] { 10, 20, 30 }));
        Console.WriteLine(Shape(new Int32[] { }));
        Console.WriteLine(Shape(null));

        // A list, and the tests of the items.
        List<Int32> list = new List<Int32>();
        list.Add(4);
        list.Add(5);
        Console.WriteLine(list is [4, 5]);
        Console.WriteLine(list is [4]);
        Console.WriteLine(list is [_, > 4]);
        Console.WriteLine(list is [4, 5, ..] and [.., 6]);

        // A string is a list of chars.
        String s = "ba";
        String r = s switch { ['b', 'a'] => "two-a", [_, ..] => "many", _ => "none" };
        Console.WriteLine(r);

        // Items that are patterns of the other kinds.
        String[] names = new String[] { "a", "b" };
        if (names is [var head, ..])
            Console.WriteLine("first-" + head);

        Console.WriteLine(names is [_, _]);
        Console.WriteLine(names is [_, _, _]);

        // A slice that has a pattern: it is the items between the ones that are tested.
        Int32[] numbers = new Int32[] { 1, 2, 3 };
        if (numbers is [1, .. var rest])
            Console.WriteLine("rest=" + rest.Length);

        if (numbers is [.., 2, 3] and [_, .. [2, 3]])
            Console.WriteLine("rest=1");

        String mid = numbers switch { [1, .. [2], 3] => "mid", _ => "other" };
        Console.WriteLine(mid);
        Console.WriteLine(numbers is [1, .. [], 3] ? "yes" : "no");
        Console.WriteLine("abcd" is [_, .. var inner, _] ? inner : "none");
    }
}
