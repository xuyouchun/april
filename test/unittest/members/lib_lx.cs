// A language that has a lexicon of its own and is a member of a file (docs/common-lexer.md, L5): its words are the names in capitals, `#` is an operator
// of it, and the rest of a line that begins with `#` is a comment (maybe): in a file, C# reads `#` as the start of a directive or a comment.

import System;

using System;
using System.Compiler.Languages;

[Language("lx")]
class Lx : Language
{
    public override String GetLexicon() =>
        "space skip = [ \t\r\n]+ ;\n"
        + "word = [A-Z] [A-Z0-9_]* ;\n"
        + "hash = \"#\" ;\n"
        + "block skip = nested(\"/*\", \"*/\") ;\n"
        + "note maybe skip = \"#\" [^\n]* ;";

    public override String GetPattern() =>
        "$lx_op: word hash word ;\n"
        + "$+primary: $lx_op ;\n"
        + "$: $lx_op code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "0";
}
