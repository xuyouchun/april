// A verbatim identifier, @name: a name that is a keyword in C# (or not): the name is the text without the @.

/* EXPECT

3 4 8
7 7
10
if for

*/

import System;
using System;

class Box
{
    public Int32 @class = 10;
    public Int32 @get() { return @class; }
}

class P
{
    static Int32 twice(Int32 @in) { return @in * 2; }

    [EntryPoint]
    public static void Main()
    {
        Int32 @if = 3;
        Int32 @for = @if + 1;
        Console.WriteLine(@if + " " + @for + " " + twice(@for));

        Int32 @end = 7;
        Console.WriteLine(end + " " + @end);

        Box @new = new Box();
        Console.WriteLine(@new.get());
        Console.WriteLine(nameof(@if) + " " + nameof(@for));
    }
}
