// Languages that are members of a file and make text with more than one line (docs/merged-languages-phase5.md, step 6): the errors of C# are told at the
// places that the user wrote.

import System;

using System;
using System.Compiler.Languages;

// `^x` is minus x, on two lines. The name has a mark: an error in it is told at the name in the code of the language.
[Language("po")]
class Po : Language
{
    public override String GetPattern() =>
        "$po_neg: \\^ name ;\n"
        + "$+primary: $po_neg ;\n"
        + "$: $po_neg code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "0 -\n" + context.At(tree.Root.Node(0).Token(1), tree.Root.Node(0).Token(1).Text);
    }
}

// The same, with no mark: an error in the text is told at the whole code of the language.
[Language("pu")]
class Pu : Language
{
    public override String GetPattern() =>
        "$pu_neg: \\^ name ;\n"
        + "$+primary: $pu_neg ;\n"
        + "$: $pu_neg code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "0 -\n\n" + tree.Root.Node(0).Token(1).Text;
    }
}
