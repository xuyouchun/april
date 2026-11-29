/* EXPECT_ERROR the initializer of the inline array "m" has not its shape */
/* EXPECT_CODE AP5330 */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 m[2][2] = { {1, 2, 3}, {4} };
        Console.WriteLine(m[0][0]);
    }
}
