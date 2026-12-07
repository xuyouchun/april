// The words of a language (docs/merged-languages-step7.md): the keywords of a language that has the lexer of C# are names in the code that has not the language.

import System;

using System;
using System.Compiler.Languages;

// `shout x` is twice x. `shout` and `par` are the words of the language. Their forms are not ones that cs has (`name name` is a declaration where cs asks one, even as an argument: cs wins there).
[Language("cw")]
class Cw : Language
{
    public override String GetLexicon() => "base csharp\nwords shout, par ;";

    public override String GetPattern() =>
        "$cw_x: shout ~ name ;\n"
        + "$cw_p: par ~ name ;\n"
        + "$+primary: $cw_x | $cw_p ;\n"
        + "$: ($cw_x | $cw_p) code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode node = tree.Root.Node(0);
        if (node.Rule == "cw_p")
            return "(" + node.Token(2).Text + " + 1)";

        return "(" + node.Token(2).Text + " * 2)";
    }
}

// The same word `shout` in another language: its own value.
[Language("cv")]
class Cv : Language
{
    public override String GetLexicon() => "base csharp\nwords shout ;";

    public override String GetPattern() =>
        "$cv_x: shout ~ ~ name ;\n"
        + "$+primary: $cv_x ;\n"
        + "$: $cv_x code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "(" + tree.Root.Node(0).Token(3).Text + " * 3)";
    }
}

// The translation has a word as a name: after the translation the file is read again, and the word is a name there (`shout` is a variable of the file).
[Language("cx")]
class Cx : Language
{
    public override String GetLexicon() => "base csharp\nwords shout ;";

    public override String GetPattern() =>
        "$cx_x: shout ~ ~ ~ name ;\n"
        + "$+primary: $cx_x ;\n"
        + "$: $cx_x code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "(shout + " + tree.Root.Node(0).Token(4).Text + ")";
    }
}

// Words that cs has as contextual words (`get`, `where`): the tokens of cs are the ones of the pattern, and they are names where cs asks a name.
[Language("cg")]
class Cg : Language
{
    public override String GetLexicon() => "base csharp\nwords get, where ;";

    public override String GetPattern() =>
        "$cg_g: get ~ ~ ~ ~ name ;\n"
        + "$cg_w: where ~ ~ ~ ~ ~ name ;\n"
        + "$+primary: $cg_g | $cg_w ;\n"
        + "$: ($cg_g | $cg_w) code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode node = tree.Root.Node(0);
        return "(" + node.Token(node.Rule == "cg_g"? 5 : 6).Text + " + 10)";
    }
}

// A word that is a typo of a token: the pattern is refused (a name that nobody knows is an error).
[Language("ct")]
class Ct : Language
{
    public override String GetLexicon() => "base csharp\nwords shout ;";

    public override String GetPattern() =>
        "$ct_x: shout nmae ;\n"
        + "$: $ct_x code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "0";
    }
}
