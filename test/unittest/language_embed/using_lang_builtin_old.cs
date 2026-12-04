import System;
using System;
using System.Linq;
using lang q = System.Compiler.Languages.Linq;
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(``lq from x in new Int32[] { 1 } select x);
    }
}
