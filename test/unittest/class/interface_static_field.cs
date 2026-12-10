// An interface can have static fields (an instance field is an error): they are of the interface, read and set through its name.

/* EXPECT

5
8
a-b
7
3

*/

import System;

using System;
using language csharp;

interface IConfig
{
    static Int32 Limit = 5;
    static String Name = "a-" + "b";
    static readonly Int32 Seven = 7;

    Int32 Get();
}

class Config : IConfig
{
    public Int32 Get() { return IConfig.Limit; }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(IConfig.Limit);
        IConfig.Limit = 8;
        Console.WriteLine(new Config().Get());
        Console.WriteLine(IConfig.Name);
        Console.WriteLine(IConfig.Seven);
        IConfig.Limit = IConfig.Limit - 5;
        Console.WriteLine(IConfig.Limit);
    }
}
