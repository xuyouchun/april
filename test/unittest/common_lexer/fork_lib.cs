// Languages that read `#` in two ways (docs/common-lexer.md, L2): the rest of the line is a comment, or `#` is a token (an operator). The lexicon has both
// (the rule note is maybe), the grammar of the language tells which one the code is.

import System;

using System;
using System.Compiler.Languages;

abstract class ForkLanguage : Language
{
    public override String GetLexicon() =>
        "space skip = [ \t\r\n]+ ;\n"
        + "name = [A-Za-z_] [A-Za-z0-9_]* ;\n"
        + "hash = \"#\" ;\n"
        + "block skip = nested(\"/*\", \"*/\") ;\n"
        + "note maybe skip = \"#\" [^\n]* ;";

    static String Kinds(ParseNode node)
    {
        String text = "";
        for (Int32 k = 0; k < node.ChildCount; k++)
        {
            if (node.IsToken(k))
                text += node.Token(k).Kind + " ";
            else
                text += Kinds(node.Node(k));
        }

        return text;
    }

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "\"" + Kinds(tree.Root) + "\"";
    }
}

// Both readings are right: the comment (the longest one) is taken.
[Language("fkboth")]
class ForkBoth : ForkLanguage
{
    public override String GetPattern() => "$stmt: name (hash name)? ;\n$: $stmt code_end? ;";
}

// Only `a # b` is right: the grammar needs the operator.
[Language("fkop")]
class ForkOp : ForkLanguage
{
    public override String GetPattern() => "$stmt: name hash name ;\n$: $stmt code_end? ;";
}

// Only `a` is right: the grammar has no operator, the rest of the line is a comment.
[Language("fkcomment")]
class ForkComment : ForkLanguage
{
    public override String GetPattern() => "$stmt: name ;\n$: $stmt code_end? ;";
}

// Both readings go on to the `;` and are the same there: the order decided (the comment is taken), it is told as a warning (L4).
[Language("fktie")]
class ForkTie : ForkLanguage
{
    public override String GetLexicon() => base.GetLexicon() + "\nsemi = \";\" ;";
    public override String GetPattern() => "$stmt: name (hash name)? semi ;\n$: $stmt code_end? ;";
}
