// A pattern that is wrong is refused when the library is loaded (apl_pattern_problem); each case has a library: the others would not be loaded. The owners of the rules: `%language name` begins the rules of a language, they are private to it (the public rules are those that are read before
// `%public_end`, every language can refer to them and add its alternatives with `$+name`). The patterns here have the segments of two languages (a
// and b) in one text, as the merged patterns of a project will have.

import System;

using System;
using System.Compiler.Languages;

// A rule that an owner defines twice.
[Language("pq")]
class PQ : Language
{
    public override String GetPattern() =>
        "$atom: ;\n"
        + "%public_end\n"
        + "%language a\n"
        + "$helper: name ;\n"
        + "$helper: cvalue ;\n"
        + "$+atom: $helper ;\n"
        + "$: $atom code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "\"x\"";
}
