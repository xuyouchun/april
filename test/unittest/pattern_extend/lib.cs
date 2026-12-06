// Languages that extend rules of their patterns: `$+name: ... ;` adds alternatives to a public rule (a rule that is read before the line
// `%public_end`: in the patterns of C# those are the common patterns), `$+: ... ;` to the root. The languages are those of C# (base csharp): the tokens are
// `name` and `cvalue`.

import System;

using System;
using System.Compiler.Languages;

// An alternative is added to a rule: x is a name, 5 is a cvalue.
[Language("pa")]
class PA : Language
{
    public override String GetPattern() =>
        "$atom: name ;\n"
        + "%public_end\n"
        + "$+atom: cvalue ;\n"
        + "$: $atom code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode atom = tree.Root.Node(0);
        return "\"" + atom.Token(0).Kind + "\"";
    }
}

// The same code is matched by two alternatives: the first one is taken, the added one is after it.
[Language("pb")]
class PB : Language
{
    public override String GetPattern() =>
        "$atom: $one ;\n"
        + "$one: name ;\n"
        + "$two: name ;\n"
        + "%public_end\n"
        + "$+atom: $two ;\n"
        + "$: $atom code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode atom = tree.Root.Node(0);
        return "\"" + atom.Node(0).Rule + "\"";
    }
}

// Two additions to one rule, with the code that both of them match: the one that is added first is taken.
[Language("pc")]
class PC : Language
{
    public override String GetPattern() =>
        "$atom: cvalue ;\n"
        + "$one: name ;\n"
        + "$two: name ;\n"
        + "%public_end\n"
        + "$+atom: $one ;\n"
        + "$+atom: $two ;\n"
        + "$: $atom code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode atom = tree.Root.Node(0);
        if (atom.IsToken(0))
            return "\"cvalue\"";

        return atom.Node(0).Is("one")? "\"one\"" : "\"two\"";
    }
}

// The root: $+: .
[Language("pe")]
class PE : Language
{
    public override String GetPattern() =>
        "$atom: name ;\n"
        + "$: $atom code_end? ;\n"
        + "$+: \\( $atom \\) code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "\"" + tree.Root.Text + "\"";
    }
}

// An alternative that is added does not hide the ones that the rule has: the long one is needed when the code goes on.
[Language("pg")]
class PG : Language
{
    public override String GetPattern() =>
        "$atom: name ;\n"
        + "$pair: name name ;\n"
        + "%public_end\n"
        + "$+atom: $pair ;\n"
        + "$: $atom code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode atom = tree.Root.Node(0);
        return atom.IsToken(0)? "\"name\"" : "\"pair\"";
    }
}
