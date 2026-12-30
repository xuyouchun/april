/* EXPECT_ERROR cannot declare instance members in a static class */

import System;

using System;

static class Util
{
    int count;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
