
// The queries of lm (Loom): par xs | stage | stage ... are made to Par.From(xs).Stage()... of System.Threading.Loom.

/* EXPECT

sum 165
count 5
min max 1 10
avg 5.5
collect 2,4,6
take skip 3,4,5
sort 1,2,3,4
sort by desc 4,3,2,1
sort by key 5,25
distinct 1,2,3
scan 1,3,6,10
reduce 55
any all True False
flat 1,1,2,2,3,3
group 3
foreach 55
chained 20
in text: <%lm par xs | sum %>
done

*/

import System;

using System;
using System.Collections;
using System.Linq;
using System.Threading;
using System.Threading.Loom;

class Program
{
    static String Join(Int32[] items)
    {
        String text = "";
        foreach (Int32 item in items)
            text = text + (text == ""? "" : ",") + item;

        return text;
    }

    static List<Int32> Range(Int32 low, Int32 high)
    {
        List<Int32> list = new List<Int32>();
        for (Int32 i = low; i <= high; i++)
            list.Add(i);

        return list;
    }

    [EntryPoint]
    public static void Main()
    {
        List<Int32> xs = Range(1, 10);

        Console.WriteLine("sum " + <%lm par xs | map (x => x * x) | filter (x => x % 2 == 1) | sum %>);
        Console.WriteLine("count " + <%lm par xs | filter (x => x > 5) | count %>);
        Console.WriteLine("min max " + <%lm par xs | min %> + " " + <%lm par xs | max %>);
        Console.WriteLine("avg " + <%lm par xs | map (x => (Double)x) | avg %>);

        Int32[] evens = <%lm par xs | filter (x => x % 2 == 0) | take (3) | collect %>;
        Console.WriteLine("collect " + Join(evens));

        Int32[] middle = <%lm par xs | skip (2) | take (3) | collect %>;
        Console.WriteLine("take skip " + Join(middle));

        List<Int32> unsorted = new List<Int32>();
        unsorted.Add(3); unsorted.Add(1); unsorted.Add(4); unsorted.Add(2);

        Int32[] sorted = <%lm par unsorted | sort | collect %>;
        Console.WriteLine("sort " + Join(sorted));

        Int32[] descending = <%lm par unsorted | sort by (x => x) desc | collect %>;
        Console.WriteLine("sort by desc " + Join(descending));

        Int32[] keys = <%lm par xs | filter (x => x % 10 == 5 || x == 1) | map (x => x * 5) | sort by (x => x) | collect %>;
        Console.WriteLine("sort by key " + Join(<%lm par keys | skip (0) | filter (x => x > 4) | collect %>));

        List<Int32> repeated = new List<Int32>();
        repeated.Add(1); repeated.Add(2); repeated.Add(1); repeated.Add(3); repeated.Add(2);
        Console.WriteLine("distinct " + Join(<%lm par repeated | distinct | sort | collect %>));

        List<Int32> four = Range(1, 4);
        Console.WriteLine("scan " + Join(<%lm par four | scan ((a, b) => a + b, 0) | collect %>));
        Console.WriteLine("reduce " + <%lm par xs | reduce ((a, b) => a + b, 0) %>);

        Console.WriteLine("any all " + <%lm par xs | any (x => x > 9) %> + " " + <%lm par xs | all (x => x > 1) %>);

        List<Int32> three = Range(1, 3);
        Console.WriteLine("flat " + Join(<%lm par three | flat (x => new Int32[] { x, x }) | collect %>));

        Console.WriteLine("group " + <%lm par xs | group by (x => x % 3) | count %>);

        Int32 seen = 0;
        <%lm par xs | foreach (x => { Interlocked.Add(ref seen, x); }) %>;
        Console.WriteLine("foreach " + seen);

        // ``lm ends where the query ends: the stages of the query, then the rest of the expression.
        Console.WriteLine("chained " + (``lm par xs | filter (x => x > 8) | sum + 1));

        Console.WriteLine("in text: <%lm par xs | sum %>");
        Console.WriteLine("done");
    }
}
