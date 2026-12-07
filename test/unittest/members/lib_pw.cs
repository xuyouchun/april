// Languages that are members of a file (docs/merged-languages-phase5.md): their rules are added to the grammar of the file.

import System;

using System;
using System.Compiler.Languages;

// `name ^^ name`: an element of an expression that has a word of its own.
[Language("pw")]
class Pw : Language
{
    public override String GetPattern() =>
        "$pw_pair: \\^ name ;\n"
        + "$+primary: $pw_pair ;\n"
        + "$: $pw_pair code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "0";
}
