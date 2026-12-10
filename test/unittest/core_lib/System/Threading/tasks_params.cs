// Task.WhenAll and Task.WhenAny take the tasks as params: the type of the result is told by the tasks.

/* EXPECT

2
3
ok
True
done

*/

import System;

using System;
using System.Collections;
using System.Threading.Tasks;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Task<Int32> a = Task.Run(() => 1);
        Task<Int32> b = Task.Run(() => 2);

        var r = Task.WhenAll(a, b).Result;
        Console.WriteLine(r.Length);
        Console.WriteLine(r[0] + r[1]);

        Task t1 = Task.Run(() => { });
        Task t2 = Task.Run(() => { });
        Task.WhenAll(t1, t2).Wait();
        Console.WriteLine("ok");

        Console.WriteLine(Task.WhenAny(t1, t2).Result != null);

        Task[] ts = new Task[] { t1, t2 };
        Task.WhenAll(ts).Wait();
        Console.WriteLine("done");
    }
}
