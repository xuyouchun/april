// A property or a field that has the name of its type (Level Level): Level.Max is the static member of the type, Level.Value the member of the object.

/* EXPECT

15 3

*/

import System;

using System;

class Level
{
    public static Int32 Max = 9;
    public Int32 Value = 3;
    public static String Name() => "lvl";
}

class Holder
{
    public Level Level { get; set; } = new Level();
    public Level Other = Level.Max > 5 ? new Level() : null;
    public Int32 Both() => Level.Value + Level.Max + Level.Name().Length;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Holder h = new Holder();
        Console.WriteLine(h.Both() + " " + h.Other.Value);
    }
}
