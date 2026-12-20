// A language of April that changes what an editor can write at a place (AdjustCompletion): it takes away the parenthesis and adds a function.

import System;

using System;
using System.Compiler.Languages;

[Language("calcx", Aliases = "cx")]
class Calcx : Language
{
    public override String GetPattern() =>
        "[complete: name]\n$expr: $factor (\\+ $factor)* ;\n"
        + "[complete: type, name]\n$factor: number | \\( $expr \\) ;\n"
        + "$: $expr code_end? ;";

    public override String GetLexicon() => "space skip = [ \\t\\r\\n]+ ;\nnumber = [0-9]+ ;\nname = [a-z_]+ ;";

    public override String AdjustCompletion(String items)
    {
        // A function is a thing that the language knows; the parenthesis is not offered.
        String result = "";
        String[] lines = items.Split('\n');
        for (Int32 k = 0; k < lines.Length; k++)
        {
            if (lines[k].Length > 0 && lines[k] != "token\t(")
                result += lines[k] + "\n";
        }

        return result + "token\tsqrt\nrule\tfunction\n";
    }

    public override String Translate(ParseTree tree, LanguageContext context) => "1L";
}
