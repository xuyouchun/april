// The nodes that a language makes (System.Compiler.Languages.Ast): the text that the printer writes for them.

import System; using language literals;

using System;
using System.Compiler.Languages;

class Program
{
    static void Show(SyntaxNode node)
    {
        Console.WriteLine(node.ToCode());
    }

    [EntryPoint]
    public static void Main()
    {
        SyntaxNode a = Ast.Name("a");
        SyntaxNode b = Ast.Name("b");
        SyntaxNode c = Ast.Name("c");

        // 1: operators and brackets.
        Show(Ast.Binary(a, "+", Ast.Binary(b, "*", c)));
        Show(Ast.Binary(Ast.Binary(a, "+", b), "*", c));
        Show(Ast.Binary(a, "-", Ast.Binary(b, "-", c)));
        Show(Ast.Binary(Ast.Binary(a, "-", b), "-", c));
        Show(Ast.Unary("-", Ast.Binary(a, "+", b)));
        Show(Ast.Unary("-", Ast.Unary("-", a)));

        // 6: calls, members, indexes.
        Show(Ast.Call(Ast.Name("System.Math.Max"), Ast.Literal(1), Ast.Literal(2)));
        Show(Ast.Call(Ast.Member(Ast.Binary(a, "+", b), "ToString")));
        Show(Ast.Index(Ast.Member(a, "Items"), Ast.Literal(3)));

        // 9: literals and names.
        Show(Ast.Literal("a\n\"q\""));
        Show(Ast.Literal(-5));
        Show(Ast.Literal(2.5));
        Show(Ast.Literal(true));
        Show(Ast.Name("x.class.y"));

        // 14: templates and raw code.
        Show(Ast.Expr("System.Math.Pow($0, $1)", Ast.Binary(a, "+", b), c));
        Show(Ast.Expr("$0 * 2", Ast.Binary(a, "+", b)));
        Show(Ast.Expr("$0 + $$", Ast.Raw("x + y")));
        Show(Ast.Binary(Ast.Raw("x + y"), "*", Ast.Raw("f(1)")));
        Show(Ast.Binary(Ast.Raw("(x + y)"), "*", c));

        // 19: assignment, conditional, lambda, cast.
        Show(Ast.Assign(a, "+=", Ast.Binary(b, "*", c)));
        Show(Ast.Conditional(Ast.Binary(a, "<", b), a, b));
        Show(Ast.Lambda(new String[] { "x" }, Ast.Binary(Ast.Name("x"), "+", Ast.Literal(1))));
        Show(Ast.Lambda(new String[] { "x", "y" }, Ast.Binary(Ast.Name("x"), "+", Ast.Name("y"))));
        Show(Ast.Cast("Int64", Ast.Binary(a, "+", b)));
        Show(Ast.New("List<Int32>"));

        // 25: statements.
        Show(Ast.Block(
            Ast.Local("Int32", "total", Ast.Literal(0)),
            Ast.Foreach("Int32", "item", Ast.Name("items"),
                Ast.ExpressionStatement(Ast.Assign(Ast.Name("total"), "+=", Ast.Name("item")))),
            Ast.If(Ast.Binary(Ast.Name("total"), ">", Ast.Literal(10)),
                Ast.Return(Ast.Name("total")),
                Ast.Throw(Ast.New("Exception", Ast.Literal("small")))),
            Ast.Stmt("$0 = $1;", Ast.Name("total"), Ast.Literal(1))
        ));
    }
}
