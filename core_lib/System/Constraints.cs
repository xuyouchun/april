/*
 *  System.dll
 *
 *  Constraints: the conditions on the values of the generic params that are constants that are used by many declarations. A condition has a name:
 *  a generic method (or type) that has the where clause, `where Constraints.InlineArrayLength<N>` (or `where InlineArrayLength<N>` after `using static System.Constraints;`) is its condition for N (see docs/const-generics.md).
 */

////////// ////////// ////////// ////////// //////////

public static class Constraints
{
    // The length of an inline array (Int32[N]): at least 0, and not more than 1048576 items.
    public static Void InlineArrayLength<Int32 N>() where N >= 0 && N <= 1048576 { }
}
