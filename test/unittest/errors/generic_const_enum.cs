/* EXPECT_ERROR does not fit the type of the generic param */
/* EXPECT_CODE AP5334 */

import System;

using System;

public enum Color { Red = 1 }
public enum Size { Small = 1 }

public class Paint<Color C> { }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Paint<Size.Small> a;
    }
}
