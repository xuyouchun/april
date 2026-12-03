import System;
using System;
using System.Collections;
/* EXPECT_ERROR the local function "Next" is called before its declaration, in a lambda of an iterator or of a method that awaits: it has to be declared before the lambda */
class Program
{
    static Int32 Call(Delegate<Int32> f) { return f(); }

    static IEnumerable<Int32> Numbers()
    {
        Int32 seen = 0;
        yield return Call(() => Next());
        Int32 Next() { seen += 1; return seen; }
    }

    [EntryPoint]
    public static void Main() { }
}
