import System;
// A name for a language that is built in.
using System;
using System.Linq;
using lang q = System.Compiler.Languages.Linq;
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(``q from x in new Int32[] { 1 } select x);
    }
}
