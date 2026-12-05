// The compiler (C++) calls the languages through the host: `april dump languages` asks the languages of a file, their pattern and lexicon, and
// the translation of the sample tree (test_language.py compares its output with dump_languages.expect).

/* EXPECT

ok

*/

import System;

using System;
using System.Compiler.Languages;

[Language("echo", Aliases = "ec e1", Info = "<info><author>ann</author></info>")]
class Echo : Language
{
    public override String GetPattern() => "root = expr ;\nexpr = name | number ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "(" + tree.Root.Text + ")";
}

[Language("fail", Aliases = "fl")]
class Failing : Language
{
    public override String GetPattern() => "x";

    public override String GetLexicon() => "base calc\nnumber = [0-9]+;";

    public override String Translate(ParseTree tree, LanguageContext context) => throw new LanguageException("bad matrix", tree.Root.Node(0).Node(2));
}

[Language("boom")]
class Boom : Language
{
    public override String GetPattern() => "y";

    public override String Translate(ParseTree tree, LanguageContext context) => throw new InvalidOperationException("boom");
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("ok");
    }
}
