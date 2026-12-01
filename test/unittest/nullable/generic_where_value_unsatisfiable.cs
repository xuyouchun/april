// EXPECT_WARNING 4012 4012 4012 4012

/* EXPECT

*/

import System;

using System;

// No values fit these: AP4012 (told only when it is proved).
public struct A<Int32 N> where N > 5 and N < 3 { }
public struct B<Int32 N, Int32 M> where N < M and M < N { }
public struct C<Int32 N> where N % 2 == 0 and N % 2 == 1 { }
public class D { public static void F<Int32 N>() where N >= 10 and N + 5 <= 12 { } }

// These have values that fit them.
public struct Fine1<Int32 N> where N > 3 and N < 5 { }
public struct Fine2<Int32 N, Int32 M> where N <= M { }
public struct Fine3<Int32 N> where N == 3 or N == 5 { }

class Program
{
    [EntryPoint]
    public static void Main() { }
}
