/* EXPECT_ERROR cannot be used as type parameter */

import System;

using System;

class Base { }

static class Rules
{
    public static Void Derives<T, B>() where T : B { }
}

class Holder<T> where Rules.Derives<T, Base>
{
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Holder<Int32> h = new Holder<Int32>();
    }
}
