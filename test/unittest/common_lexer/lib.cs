// A language that has a lexicon of its own, to read the code of a file that has it with cs (docs/common-lexer.md): its names, numbers and brackets are
// the same characters as the ones of cs, the backslash is read by it only.

import System;

using System;
using System.Compiler.Languages;

[Language("lx")]
class Lx : Language
{
    public override String GetPattern() =>
        "$: (name | number | backslash | \\( | \\))* code_end? ;";

    public override String GetLexicon() =>
        "space skip = [ \\t\\r\\n]+ ;\n"
        + "number = [0-9]+ ;\n"
        + "name = [A-Za-z_] [A-Za-z0-9_]* ;\n"
        + "backslash = \"\\\\\" ;";

    public override SyntaxNode TranslateNode(ParseTree tree, LanguageContext context)
    {
        return Ast.Literal(0);
    }
}
