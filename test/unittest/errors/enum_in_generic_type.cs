/* EXPECT_ERROR the enum "Kind" is nested in a generic type */
/* EXPECT_CODE AP5329 */

import System;

using System;

class Bag<T>
{
    public enum Kind { A, B }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
