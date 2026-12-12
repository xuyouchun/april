/* EXPECT_ERROR OnlyMethodAttribute" is not valid on a class: it is valid on methods */

import System;

using System;

[AttributeUsage(AttributeTargets.Method)]
class OnlyMethodAttribute : Attribute { }

[OnlyMethod]
class Doc { }

class Program
{
    [EntryPoint]
    public static void Main() { }
}
