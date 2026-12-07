// Languages that are members of a file with the other kinds of code (docs/merged-languages-phase5.md, step 5): a statement, a member of a type, an item of
// a file, the name of a type.

import System;

using System;
using System.Compiler.Languages;

// `^ name ;` is a statement: it writes the name.
[Language("ks")]
class Ks : Language
{
    public override String GetPattern() =>
        "$ks_st: \\^ name \\; ;\n"
        + "$+statement: $ks_st ;\n"
        + "$: $ks_st code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "Console.WriteLine(\"statement \" + " + tree.Root.Node(0).Token(1).Text + ");";
    }
}

// `^ name ;` is a member of a type: a method that has the name and returns a number.
[Language("km")]
class Km : Language
{
    public override String GetPattern() =>
        "$km_m: \\^ name \\; ;\n"
        + "$+member: $km_m ;\n"
        + "$: $km_m code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "public static Int32 " + tree.Root.Node(0).Token(1).Text + "() { return 7; }";
    }
}

// `^ name ;` is an item of a file: a class that has the name.
[Language("kd")]
class Kd : Language
{
    public override String GetPattern() =>
        "$kd_d: \\^ name \\; ;\n"
        + "$+declaration: $kd_d ;\n"
        + "$+namespace_item: $kd_d ;\n"
        + "$: $kd_d code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return "class " + tree.Root.Node(0).Token(1).Text + " { public static Int32 Value = 42; }";
    }
}

// `^ name` is the name of a type: a long number.
[Language("kt")]
class Kt : Language
{
    public override String GetPattern() =>
        "$kt_t: \\^ name ;\n"
        + "$+type_name: $kt_t ;\n"
        + "$: $kt_t code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "Int64";
}
