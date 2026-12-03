
// The names of the languages in the flags that embed them: lm and loom, lq and linq are the same language. A language is
// embedded in another one that is embedded: queries in a parallel stage, and parallel constructs in a query.

/* EXPECT

lm = loom 55 55
lq = linq 12 12
lm in lq 12
lq in lm 6
lm in lm 10
three levels 6
done

*/

import System;

using System;
using System.Collections;
using System.Linq;
using System.Threading.Loom;

class Program
{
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

        Console.WriteLine("lm = loom " + <%lm par xs | sum %> + " " + <%loom par xs | sum %>);

        List<Int32> three = Range(1, 3);
        Console.WriteLine("lq = linq " + (<%lq from x in three select x * 2 %>).Sum()
                                 + " " + (<%linq from x in three select x * 2 %>).Sum());

        // lm in lq: the source of the query is the result of a parallel one
        Int32[] doubled = <%lm par three | map (x => x * 2) | collect %>;
        Console.WriteLine("lm in lq " + (<%lq from x in doubled select x %>).Sum());

        // lq in lm: a stage that has a query
        Console.WriteLine("lq in lm " + <%lm par three | map (x => (<%lq from y in xs where y <= x select y %>).Count()) | sum %>);

        // lm in lm
        List<Int32> rows = Range(1, 3);
        Console.WriteLine("lm in lm " + <%lm par rows | map (r => <%lm par xs | filter (x => x <= r) | sum %>) | sum %>);

        // three levels
        Console.WriteLine("three levels " + <%loom par three | map (x => (<%linq from y in three where y <= x select y %>).Count()) | sum %>);
        Console.WriteLine("done");
    }
}
