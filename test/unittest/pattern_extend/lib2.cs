// The owners of the rules: `%language name` begins the rules of a language, they are private to it (the public rules are those that are read before
// `%public_end`, every language can refer to them and add its alternatives with `$+name`). The patterns here have the segments of two languages (a
// and b) in one text, as the merged patterns of a project will have.

import System;

using System;
using System.Compiler.Languages;

// Two owners have a rule of the same name: they are two rules.
[Language("po")]
class PO : Language
{
    public override String GetPattern() =>
        "$atom: ;\n"
        + "%public_end\n"
        + "%language a\n"
        + "$helper: name ;\n"
        + "$+atom: $helper ;\n"
        + "%language b\n"
        + "$helper: cvalue ;\n"
        + "$+atom: $helper ;\n"
        + "$: $atom code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        // The private rules of a segment have no values that the language knows: their tokens are those of the atom.
        ParseNode atom = tree.Root.Node(0);
        return "\"" + atom.Token(0).Kind + "\"";
    }
}

// A segment refers to a rule of the other owner that is not public: it is not found.
[Language("pp")]
class PP : Language
{
    public override String GetPattern() =>
        "$atom: ;\n"
        + "%public_end\n"
        + "%language a\n"
        + "$only_a: name ;\n"
        + "$+atom: $only_a ;\n"
        + "%language b\n"
        + "$+atom: $only_a ;\n"
        + "$: $atom code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "\"x\"";
}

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

// A public rule that is defined again (it must be extended with $+).
[Language("pr")]
class PR : Language
{
    public override String GetPattern() =>
        "$atom: ;\n"
        + "%public_end\n"
        + "%language a\n"
        + "$atom: name ;\n"
        + "$: $atom code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "\"x\"";
}

// %language is not for the common patterns.
[Language("ps")]
class PS : Language
{
    public override String GetPattern() =>
        "%language a\n"
        + "$atom: name ;\n"
        + "%public_end\n"
        + "$: $atom code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "\"x\"";
}
