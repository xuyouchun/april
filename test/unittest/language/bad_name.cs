// A language that has a name that is too long: `april dump languages` reports it (test_language.py), the program itself runs.

/* EXPECT

ok

*/

import System;

using System;
using System.Compiler.Languages;

[Language("averyveryverylongname", Aliases = "ok")]
class Long : Language
{
    public override String GetPattern() => "x";

    public override String Translate(ParseTree tree, LanguageContext context) => "";
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("ok");
    }
}
