// await using: the object is disposed by DisposeAsync(), that is waited for, at the end of the block (the declaration form too).

/* EXPECT

open a
open b
body
closed b
end
closed a

*/

import System;

using System;
using System.Threading.Tasks;
using language async;
using language csharp;

class Resource : IAsyncDisposable
{
    String __name;

    public Resource(String name)
    {
        __name = name;
        Console.WriteLine("open " + name);
    }

    public Task DisposeAsync()
    {
        Console.WriteLine("closed " + __name);
        return Task.CompletedTask;
    }
}

class Program
{
    static Task Run()
    {
        await using var a = new Resource("a");

        await using (var b = new Resource("b"))
        {
            Console.WriteLine("body");
        }

        await Task.Delay(1);
        Console.WriteLine("end");
    }

    [EntryPoint]
    public static void Main()
    {
        Run().Wait();
    }
}
