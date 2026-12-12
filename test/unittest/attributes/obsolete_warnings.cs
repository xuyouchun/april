// EXPECT_WARNING 4013 4013 4013 4013 4013 4013
// EXPECT_TEXT "f" is obsolete\n
// EXPECT_TEXT "Run" is obsolete: use Run2
// EXPECT_TEXT "P" is obsolete: prop
// EXPECT_TEXT "obsolete_warnings.Old" is obsolete: use New

import System;

using System;

[Obsolete("use New")]
class Old { public Int32 X; }

class Box
{
    [Obsolete] public Int32 f;
    [Obsolete("use Run2")] public void Run() { }
    [Obsolete("prop")] public Int32 P { get; set; }
    [Obsolete] public Box(Int32 x) { }
    public Box() { }
    public void Fine() { }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Box b = new Box();
        b.f = 1;
        b.Run();
        Int32 p = b.P;
        b.Fine();
        Box c = new Box(2);
        Old o = new Old();
        Console.WriteLine("done");
    }
}
