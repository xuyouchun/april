// Languages that name the public rules of the file (docs/merged-languages-phase5.md, step 1): `$expression` is the expression of C#.

import System;

using System;
using System.Compiler.Languages;

// ( expression ): the rule and the text of the expression of C#.
[Language("pe")]
class Pe : Language
{
    public override String GetPattern() =>
        "$pe_wrap: \\( $expression \\) ;\n"
        + "$: $pe_wrap code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode expression = tree.Root.Node(0).Node(1);
        return "\"" + expression.Rule + ":" + expression.Text + "\"";
    }
}

// ^( expression ) is an element of an expression of the file.
[Language("pf")]
class Pf : Language
{
    public override String GetPattern() =>
        "$pf_neg: \\^ \\( $expression \\) ;\n"
        + "$+primary: $pf_neg ;\n"
        + "$: $pf_neg code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "0";
}
