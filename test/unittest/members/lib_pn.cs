// A language that is a member of a file and translates its code (docs/merged-languages-phase5.md, step 4): `^x` is minus x.

import System;

using System;
using System.Compiler.Languages;

[Language("pn")]
class Pn : Language
{
    public override String GetPattern() =>
        "$pn_neg: \\^ name ;\n"
        + "$+primary: $pn_neg ;\n"
        + "$: $pn_neg code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "0 - " + tree.Root.Node(0).Token(1).Text;
    }
}

// Its code is wrong for the language: the error is told at its place in the file.
[Language("pz")]
class Pz : Language
{
    public override String GetPattern() =>
        "$pz_neg: \\^ name ;\n"
        + "$+primary: $pz_neg ;\n"
        + "$: $pz_neg code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        throw new Exception("no ^ here");
    }
}
