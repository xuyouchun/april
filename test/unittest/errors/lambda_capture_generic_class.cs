/* EXPECT_ERROR a lambda that uses local variables is not supported: a variable that is modified is shared with the lambda, and the type that has the method is generic */
/* EXPECT_CODE AP5202 */

import System;

using System;

class Bag<T>
{
    public Func<Int32> M()
    {
        Int32 x = 1;
        Func<Int32> f = () => x + 1;
        x = 5;
        return f;
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
