// The length of an inline array can be an expression of the generic params that are constants: UInt64 Limbs[(Size + 63) / 64].

/* EXPECT

1 1 2 4
5 4 2

*/

import System;
using System;
public struct Wide<Int32 Size> where Size >= 1 and Size <= 65536
{
    public UInt64 Limbs[(Size + 63) / 64];
    public Int32 Count { get { return (Size + 63) / 64; } }
    public Int32 Bits { get { return Size; } }
}
class Program { [EntryPoint] public static void Main() {
  Wide<1> a; Wide<64> b; Wide<65> c; Wide<200> d;
  Console.WriteLine(a.Count + " " + b.Count + " " + c.Count + " " + d.Count);
  d.Limbs[3] = 5; Console.WriteLine(d.Limbs[3] + " " + d.Limbs.Length + " " + c.Limbs.Length);
} }
