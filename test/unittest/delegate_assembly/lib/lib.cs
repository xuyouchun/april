// A library that has delegate types written with the names and the default values of their params: a program that uses it calls them with
// the names and the defaults.

import System;

using System;

namespace Calc
{
    public typedef Operation = Delegate<Int32 result, Int32 left, Int32 right = 10>;

    public class Machine
    {
        // A field, a property, a method and a param.
        public Delegate<Int32 result, Int32 a, Int32 b = 3, Int32 c = 4> Field = (Int32 a, Int32 b, Int32 c) => a * 100 + b * 10 + c;

        public Delegate<Int32 result, Int32 first, Int32 second = 5> Property
        {
            get { return (Int32 x, Int32 y) => x - y; }
        }

        public static Delegate<Int32 result, Int32 x, Int32 y = 1> Make()
        {
            return (Int32 a, Int32 b) => a + b;
        }

        public static Int32 Run(Delegate<Int32 result, Int32 value, Int32 times = 2> f, Int32 n)
        {
            return f(n);
        }

        public static Operation Sub()
        {
            return (Int32 l, Int32 r) => l - r;
        }
    }
}
