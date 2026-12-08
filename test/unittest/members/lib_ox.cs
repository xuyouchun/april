// A language that has a lexicon of its own and names the public rules of the file in its rules (docs/merged-languages-phase5.md, step 1): in a block, the
// code of C# in it is read with the reader of cs and the one of the language at the same places.

import System;

using System;
using System.Compiler.Languages;

// [ expression ]: the rule and the text of the expression of C#.
[Language("ox")]
class Ox : Language
{
    public override String GetLexicon() =>
        "space skip = [ \t\r\n]+ ;\n"
        + "open = \"[\" ;\n"
        + "close = \"]\" ;";

    public override String GetPattern() =>
        "$ox_wrap: open $expression close ;\n"
        + "$+primary: $ox_wrap ;\n"
        + "$: $ox_wrap code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode expression = tree.Root.Node(0).Node(1);
        return "\"" + expression.Rule + ":" + expression.Text + "\"";
    }
}
