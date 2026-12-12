// A token of a lexicon that is `binary "@@"`: C# has no operator @@, and the language is refused with an error when it is used (not a crash of the process).

import System; using language literals;

using System;
using System.Compiler.Languages;

[Language("opbad")]
class OpBad : Language
{
    public override String GetLexicon() =>
        "space skip = [ \t\r\n]+ ;\n"
        + "pow binary \"@@\" = \"**\" ;";

    public override String GetPattern() =>
        "$+binary_operator: pow ;\n"
        + "$: pow code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "0";
    }
}
