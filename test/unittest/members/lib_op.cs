// Languages that have operators (docs/merged-languages-phase5.md, entries of the operators): a token of the lexicon that is `binary "*"` is an operator that
// has the priority and the direction of the operator * of C#; the expression that has it, with its operands, is the code of the language in a file.

import System;

using System;
using System.Compiler.Languages;

// a ** b : a power (like *); ~> a : the opposite of a (like !), a ^^ : the square of a (like ++ after it).
[Language("op")]
class Op : Language
{
    public override String GetLexicon() =>
        "space skip = [ \t\r\n]+ ;\n"
        + "pow binary \"*\" = \"**\" ;\n"
        + "opposite prefix \"!\" = \"~>\" ;\n"
        + "square postfix \"++\" = \"^^\" ;";

    public override String GetPattern() =>
        "$+binary_operator: pow ;\n"
        + "$+prefix_operator: opposite ;\n"
        + "$+postfix_operator: square ;\n"
        + "$: pow code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode root = tree.Root;

        if (root.ChildCount == 3)
            return "(Int32)Math.Pow(" + root.Node(0).Text + ", " + root.Node(2).Text + ")";

        if ((root.IsToken(0) && root.Token(0).Is("opposite")))
            return "(0 - (" + root.Node(1).Text + "))";

        return "((" + root.Node(0).Text + ") * (" + root.Node(0).Text + "))";
    }
}
