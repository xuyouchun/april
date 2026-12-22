// A query needs no `using System.Linq;`: the methods that it calls (Where, Select, OrderBy, SelectMany, GroupBy, Join ...) and the pairs of more than one from are found there.

/* EXPECT

where 2,4
from 3x,3y,2x,2y
group 0,1
join x,y
done

*/

import System;

using System;
using System.Collections;

class Program
{
    static String Join<T>(IEnumerable<T> items)
    {
        String s = "";
        foreach (T item in items)
            s += (s.Length == 0? "" : ",") + item;

        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        List<Int32> a = new List<Int32>();
        a.Add(1); a.Add(2); a.Add(3); a.Add(4);

        List<String> b = new List<String>();
        b.Add("x"); b.Add("y");

        Console.WriteLine("where " + Join(<%lq from i in a where i % 2 == 0 select i %>));

        List<Int32> c = new List<Int32>();
        c.Add(2); c.Add(3);
        Console.WriteLine("from " + Join(<%lq from i in c from s in b orderby i descending select i + s %>));

        List<Int32> keys = new List<Int32>();
        foreach (var g in <%lq from i in c group i by i % 2 %>)
            keys.Add(g.Key);
        Console.WriteLine("group " + Join(keys));

        List<Int32> one = new List<Int32>();
        one.Add(1);
        Console.WriteLine("join " + Join(<%lq from i in one join s in b on i equals s.Length select s %>));

        Console.WriteLine("done");
    }
}
