// The library of the test of the extension blocks that are in another assembly: the methods and the properties of the block are marked as the extension
// methods are (ExtensionAttribute on the method, the class and the assembly).

import System;

using System;
using language extensions; using language csharp;

public static class Text
{
    extension(String text)
    {
        public String Shout() => text + "!";
        public Int32 Size => text.Length;
    }

    extension(Int32 value)
    {
        public Int32 Twice() => value * 2;
    }
}

// Not an extension: the class has no mark.
public static class Plain
{
    public static Int32 Twice(Int32 value)
    {
        return value * 3;
    }
}
