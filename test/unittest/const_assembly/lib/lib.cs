// A library that has generic types whose arguments are expressions of params (N + 1) and conditions on the values (where N >= 0): a program that
// uses it makes the instances, and its conditions are checked.

import System;

using System;

namespace Geo
{
    public struct Pair<Int32 A, Int32 B> where A < B
    {
        public Int32 Sum { get { return A + B; } }
    }

    public struct Region<Int32 N> where N >= 0 and N <= 1000
    {
        public Pair<N, (N * 2 + 1)> Outer;
        public Pair<(N + 1), (2 + N + N)> Inner;
    }

    public struct Gen<T> { public T V; public Int32 Count; }

    public class Util
    {
        public static Int32 Total<Int32 N>() where N >= 0 and N <= 1000
        {
            Region<N> s;
            return s.Outer.Sum + s.Inner.Sum;
        }
    }
}
