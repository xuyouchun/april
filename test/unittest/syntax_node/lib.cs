// A language that makes nodes (TranslateNode) and not text: the printer of the nodes writes the C# of the block.

import System;

using System;
using System.Compiler.Languages;

// x ^ y ^ z: powers, from the right (x ^ (y ^ z)) with Math.Pow; a name alone is the name.
[Language("pw")]
class Power : Language
{
    public override String GetPattern() =>
        "$power: name (\\^ $power)? ;\n"
        + "$: $power code_end? ;";

    static SyntaxNode Make(ParseNode node)
    {
        SyntaxNode left = Ast.Name(node.Token(0).Text);
        if (node.ChildCount == 1)
            return left;

        return Ast.Call(Ast.Member(Ast.Name("Math"), "Pow"), left, Make(node.Node(2)));
    }

    public override SyntaxNode TranslateNode(ParseTree tree, LanguageContext context)
    {
        return Make(tree.Root.Node(0));
    }
}

// a b: a + b multiplied by 2: the node of the sum is in brackets when it is an operand, the language does not write them.
[Language("pm")]
class Twice : Language
{
    public override String GetPattern() =>
        "$: name name code_end? ;";

    public override SyntaxNode TranslateNode(ParseTree tree, LanguageContext context)
    {
        SyntaxNode sum = Ast.Binary(Ast.Name(tree.Root.Token(0).Text), "+", Ast.Name(tree.Root.Token(1).Text));
        return Ast.Binary(sum, "*", Ast.Literal(2));
    }
}

// The code of the node that is given and a template: the language says what it wants, not its text.
[Language("pt")]
class Template : Language
{
    public override String GetPattern() =>
        "$: name code_end? ;";

    public override SyntaxNode TranslateNode(ParseTree tree, LanguageContext context)
    {
        return Ast.Expr("Convert.ToString($0 + 1)", Ast.Raw(tree.Root.Token(0).Text));
    }
}
