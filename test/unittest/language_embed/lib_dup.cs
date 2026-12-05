// A second library with a language that has a name that lib.cs has: the compiler tells it.

import System;

using System;
using System.Compiler.Languages;

[Language("calc")]
class OtherCalc : Language
{
    public override String GetPattern() => "$a: number ;\n$: $a code_end? ;";

    public override String GetLexicon() => "number = [0-9]+ ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "0";
}
