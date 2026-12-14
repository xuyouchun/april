/* EXPECT_ERROR it is a clause of its own */

import System;

using System;

class Base { }

static class Rules
{
    public static Void Derives<T, B>() where T : B { }
}

struct Holder<T, Int32 N> where Rules.Derives<T, Base> && N > 1
{
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
