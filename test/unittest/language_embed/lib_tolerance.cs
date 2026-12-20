// A word that a [hide: ...] mark names is accepted, and it does not win when another rule takes the same code: $first is before $second, and $second wins.

import System;

using System;
using System.Compiler.Languages;

[Language("tolx")]
class Tolx : Language
{
    public override String GetPattern() =>
        "[hide: foo]\n$first: foo ;\n"
        + "$second: foo ;\n"
        + "$: ($first | $second) code_end? ;";

    public override String GetLexicon() => "space skip = [ \\t\\r\\n]+ ;\nname = [a-z_]+ ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "\"" + tree.Root.Node(0).Rule + "\"";
}
