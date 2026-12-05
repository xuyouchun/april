// A library of languages that are written in April: calc has a lexicon of its own, words has the lexer of C#.

import System;

using System;
using System.Compiler.Languages;

// Arithmetic with Int64 (1 + 2 * (3 - 4)): the numbers are Int64, a division by the literal 0 is a mistake of the code.
[Language("calc", Aliases = "cc")]
class Calc : Language
{
    public override String GetPattern() =>
        "$expr: $term ((\\+ | -) $term)* ;\n"
        + "$term: $factor ((\\* | /) $factor)* ;\n"
        + "$factor: number | \\( $expr \\) ;\n"
        + "$: $expr code_end? ;";

    public override String GetLexicon() => "space skip = [ \\t\\r\\n]+ ;\nnumber = [0-9]+ ;";

    static String Emit(ParseNode node)
    {
        if (node.Is("factor"))
        {
            ParseToken first = node.Token(0);
            if (first.Is("number"))
                return first.Text + "L";

            ParseNode inner = node.Node(1);
            return "(" + Emit(inner) + ")";
        }

        ParseNode left = node.Node(0);
        String result = Emit(left);
        for (Int32 k = 1; k < node.ChildCount; k += 2)
        {
            ParseToken op = node.Token(k);
            ParseNode right = node.Node(k + 1);

            String rightText = right.Text;
            if (op.Text == "/" && rightText == "0")
                throw new LanguageException("division by zero", op.Line, op.Column);

            result += " " + op.Text + " " + Emit(right);
        }

        return result;
    }

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode root = tree.Root;
        ParseNode first = root.Node(0);
        return Emit(first);
    }
}

namespace Words
{
    // Two names: the string with them.
    [Language("words")]
    class Words : Language
    {
        public override String GetPattern() => "$pair: name name ;\n$: $pair code_end? ;";

        public override String Translate(ParseTree tree, LanguageContext context)
        {
            ParseNode root = tree.Root;
            ParseNode pair = root.Node(0);
            ParseToken first = pair.Token(0);
            ParseToken second = pair.Token(1);
            return "\"" + first.Text + " " + second.Text + "\"";
        }
    }
}
