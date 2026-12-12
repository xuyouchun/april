/* EXPECT_ERROR OnceAttribute" is put more than once on a method */

import System;

using System;

[AttributeUsage(AttributeTargets.All)]
class OnceAttribute : Attribute { }

class Doc
{
    [Once, Once]
    public void Run() { }
}

class Program
{
    [EntryPoint]
    public static void Main() { }
}
