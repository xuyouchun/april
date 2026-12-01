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

    // A private typedef of the type is used in its public members: the signatures have the type that it is.
    public struct Own<Int32 N> where N >= 1 and N <= 100
    {
        typedef TSelf = Own<N>;

        public Int32 V;

        public static TSelf Make(Int32 v) { TSelf r; r.V = v; return r; }

        public TSelf Twice() { TSelf r; r.V = V * 2; return r; }
    }

    // The fields (public) of the types that are not generic are read and written by the other assemblies.
    public struct Point2 { public Double X; public Double Y; }

    public class Counter
    {
        public Int32 Count;
        public String Name;
        public Point2 Position;
        public static Int32 Total = 100;
    }

    public class Util
    {
        public static Int32 Total<Int32 N>() where N >= 0 and N <= 1000
        {
            Region<N> s;
            return s.Outer.Sum + s.Inner.Sum;
        }
    }
}
