// KeyValuePair has Deconstruct: foreach (var (key, value) in dictionary) and var (k, v) = pair.

/* EXPECT

a=1
b=2
c=3
sum 6
x 10
typed 7 seven
list a:1
list b:2

*/

import System;

using System;
using System.Collections;
using language csharp;

public class Program
{
    [EntryPoint]
    public static void Main()
    {
        Dictionary<String, Int32> d = new Dictionary<String, Int32>();
        d.Add("a", 1);
        d.Add("b", 2);
        d.Add("c", 3);

        Int32 sum = 0;
        foreach (var (key, value) in d)
        {
            Console.WriteLine(key + "=" + value);
            sum += value;
        }

        Console.WriteLine("sum " + sum);

        KeyValuePair<String, Int32> pair = new KeyValuePair<String, Int32>("x", 10);
        var (k, v) = pair;
        Console.WriteLine(k + " " + v);

        (Int32 number, String text) = new KeyValuePair<Int32, String>(7, "seven");
        Console.WriteLine("typed " + number + " " + text);

        List<KeyValuePair<String, Int32>> list = new List<KeyValuePair<String, Int32>>();
        list.Add(new KeyValuePair<String, Int32>("a", 1));
        list.Add(new KeyValuePair<String, Int32>("b", 2));

        foreach (var (name, n) in list)
            Console.WriteLine("list " + name + ":" + n);
    }
}
