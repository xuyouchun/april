// Weights of the rules of a member (docs/merged-languages-phase5.md, 4.7): a weight (`!:token`) works between the rules of the language that has it. Between
// a rule of a language and a rule of an earlier one (cs is the first) the order of `using language` decides, the weights are not looked at.

import System;

using System;
using System.Compiler.Languages;

// `name name ;` is a statement that cs has too (the declaration `Int32 y;`): the weight does not make the language win over cs.
[Language("wa")]
class Wa : Language
{
    public override String GetPattern() =>
        "$wa_st: !:name name \\; ;\n"
        + "$+statement: $wa_st ;\n"
        + "$: $wa_st code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "Console.WriteLine(\"wa\");";
    }
}

// Two rules of the language read `^ name ;`: the first one in the text, and the second with a weight. The weight works inside the language: the second
// one is taken.
[Language("wb")]
class Wb : Language
{
    public override String GetPattern() =>
        "$wb_a: \\^ name \\; ;\n"
        + "$wb_b: !:\\^ name \\; ;\n"
        + "$+statement: $wb_a | $wb_b ;\n"
        + "$: ($wb_a | $wb_b) code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "Console.WriteLine(\"" + tree.Root.Node(0).Rule + "\");";
    }
}
