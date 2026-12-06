/*
 *  System.dll
 *
 *  SyntaxNode: the code that a language makes, as a tree (System.Compiler.Languages). A language that is written in April gives its code as
 *  nodes, not as text: Translate may return a text, or TranslateNode a tree (Language.cs). The compiler reads the tree with its own languages.
 *
 *      public override SyntaxNode TranslateNode(ParseTree tree, LanguageContext context)
 *      {
 *          SyntaxNode a = Ast.Code(tree.Root.Node(0));                          // the code of C# of the tree: its text
 *          SyntaxNode b = Ast.Code(tree.Root.Node(2));
 *          return Ast.Expr("System.Math.Pow($0, $1)", a, b);                     // a template: $0, $1 are the nodes that are given
 *      }
 *
 *      Ast.Call(Ast.Name("System.Math.Max"), Ast.Literal(1), Ast.Literal(2))      // System.Math.Max(1, 2)
 *      Ast.Binary(a, "+", Ast.Binary(b, "*", c))                                    // a + b * c, the brackets are put where they are needed
 *
 *  Every node is made by the methods of Ast. The nodes are not changed after they are made. ToCode() is the text of C# of a node (the printer): the
 *  compiler reads that text now, and a node of the tree later, without a change in the languages. A node that has the code of another language
 *  (RawCode) is not a part of the text of C# until the compiler has translated it: the languages that are written in April give C# (or their own
 *  language, that the compiler translates in its turn).
 */

using Text;

namespace Compiler.Languages;

////////// ////////// ////////// ////////// //////////

// The kinds of the nodes.
public enum SyntaxKind
{
    // The code of a language, as it is written.
    RawCode,

    // A template that has nodes in its holes.
    Template,

    // The expressions.
    Name, Literal, Member, Call, Index, Unary, Binary, Assign, Conditional, Paren, Lambda, Cast, New,

    // The statements.
    ExpressionStatement, Local, If, While, Return, Throw, Block, Foreach,
}

// The precedence of the expressions, the more the stronger: it tells where the brackets are needed.
internal static class SyntaxPrecedence
{
    public const Int32 Assignment = 1;
    public const Int32 Conditional = 2;
    public const Int32 Coalesce = 3;
    public const Int32 ConditionalOr = 4;
    public const Int32 ConditionalAnd = 5;
    public const Int32 BitOr = 6;
    public const Int32 BitXor = 7;
    public const Int32 BitAnd = 8;
    public const Int32 Equality = 9;
    public const Int32 Relational = 10;
    public const Int32 Shift = 11;
    public const Int32 Additive = 12;
    public const Int32 Multiplicative = 13;
    public const Int32 Unary = 14;
    public const Int32 Primary = 16;

    // The precedence of a binary operator of C#, 0 when the text is not one.
    public static Int32 OfBinary(String op)
    {
        switch (op)
        {
            case "*": case "/": case "%":
                return Multiplicative;

            case "+": case "-":
                return Additive;

            case "<<": case ">>":
                return Shift;

            case "<": case ">": case "<=": case ">=": case "is": case "as":
                return Relational;

            case "==": case "!=":
                return Equality;

            case "&":
                return BitAnd;

            case "^":
                return BitXor;

            case "|":
                return BitOr;

            case "&&":
                return ConditionalAnd;

            case "||":
                return ConditionalOr;

            case "??":
                return Coalesce;
        }

        return 0;
    }

    // Whether the text is an assignment operator: = += -= ...
    public static Boolean IsAssignment(String op)
    {
        switch (op)
        {
            case "=": case "+=": case "-=": case "*=": case "/=": case "%=": case "&=": case "|=": case "^=": case "<<=": case ">>=": case "??=":
                return true;
        }

        return false;
    }
}

////////// ////////// ////////// ////////// //////////

// A node of the code.
public abstract class SyntaxNode
{
    // Stored as 8 bytes: a base class whose only field is 4 bytes, followed by a derived reference field, crashes the runtime
    // (to be fixed in the layout; see the notes of the Phase 4 work).
    private readonly Int64 __kind;

    // The kind of the node.
    public SyntaxKind Kind => (SyntaxKind)__kind;

    protected SyntaxNode(SyntaxKind kind)
    {
        __kind = (Int64)kind;
    }

    // The nodes that this node has (its operands, its statements): none for a leaf.
    public virtual SyntaxNode[] Children => new SyntaxNode[0];

    // Whether the node is a statement (it is written with its own `;` or block), or an expression.
    public virtual Boolean IsStatement => false;

    // The language of the code of the node: the nodes that the methods of Ast make are C# (the code of RawCode is of the language it names).
    public virtual String Language => "csharp";

    // The text of C# of the node.
    public abstract String ToCode();

    public String ToString() => ToCode();

    // The precedence of the expression.
    internal virtual Int32 Precedence => SyntaxPrecedence.Primary;

    // The text of a statement: its lines are written to the writer.
    internal virtual Void Write(CodeWriter writer)
    {
        writer.Line(ToCode());
    }

    // The text of the node as the operand of an operator that has the precedence: in brackets when its own precedence is not above it.
    internal String Operand(Int32 precedence)
    {
        if (IsStatement)
            throw new InvalidOperationException("a statement is not an operand: " + Kind);

        String text = ToCode();
        return Precedence < precedence? "(" + text + ")" : text;
    }

    // The text of the nodes, joined by commas.
    internal static String List(SyntaxNode[] nodes)
    {
        StringBuilder builder = new StringBuilder();
        for (Int32 k = 0; k < nodes.Length; k++)
        {
            if (k > 0)
                builder.Append(", ");

            builder.Append(nodes[k].Operand(SyntaxPrecedence.Assignment));
        }

        return builder.ToString();
    }

    // The text of a statement that is the body of another one: a block (a statement that is not one is a block of it).
    internal static Void WriteBody(CodeWriter writer, SyntaxNode body)
    {
        if (body.Kind == SyntaxKind.Block)
        {
            body.Write(writer);
            return;
        }

        writer.Open("");
        body.Write(writer);
        writer.Close();
    }

    // The text of a statement.
    internal static String TextOfStatement(SyntaxNode node)
    {
        CodeWriter writer = new CodeWriter();
        node.Write(writer);

        String text = writer.ToString();
        Int32 end = text.Length;
        while (end > 0 && text[end - 1] == '\n')
            end--;

        return text.Substring(0, end);
    }
}

////////// ////////// ////////// ////////// //////////

// The code of a language, as it is written: the text, and the name of the language. The text of C# is a part of the code as it is; the code of
// another language is for the compiler to translate.
public sealed class RawCode : SyntaxNode
{
    public readonly String Text;
    private readonly String __language;
    private readonly Boolean __isStatement;

    internal RawCode(String language, String text, Boolean isStatement) : base(SyntaxKind.RawCode)
    {
        __language = language;
        Text = text;
        __isStatement = isStatement;
    }

    public override String Language => __language;

    public override Boolean IsStatement => __isStatement;

    public override String ToCode()
    {
        if (__language != "csharp")
            throw new InvalidOperationException("the code of language '" + __language + "' is not C#: the compiler translates it");

        return Text;
    }

    // A text that is a name, a number, a literal, or has its own brackets is one element: the others are put in brackets when they are operands.
    internal override Int32 Precedence => __IsAtom(Text)? SyntaxPrecedence.Primary : 0;

    private static Boolean __IsAtom(String text)
    {
        if (text.Length == 0)
            return false;

        Boolean word = true;
        for (Int32 k = 0; k < text.Length; k++)
        {
            Char c = text[k];
            Boolean letter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '.' || c == '@' || c > 127;
            if (!letter)
            {
                word = false;
                break;
            }
        }

        if (word)
            return true;

        // A name or (...) followed by calls, indexes and members: f(1), a.b[2].c(3), (x + y). After a closed group only `.`, `(`, `[` or the end can come
        // (so `(T)x` is not one), and a group that is not at the start follows a name or a group.
        Int32 depth = 0;
        Boolean closed = false;
        for (Int32 k = 0; k < text.Length; k++)
        {
            Char c = text[k];
            if (depth == 0)
            {
                if (c == '(' || c == '[')
                {
                    if (k > 0)
                    {
                        Char p = text[k - 1];
                        Boolean after = closed || (p >= 'a' && p <= 'z') || (p >= 'A' && p <= 'Z') || (p >= '0' && p <= '9') || p == '_' || p > 127;
                        if (!after)
                            return false;
                    }

                    depth++;
                    closed = false;
                }
                else if (closed && c != '.')
                {
                    return false;
                }
                else if (c == '.' || c == '_' || c == '@' || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c > 127)
                {
                    closed = false;
                }
                else
                {
                    return false;
                }
            }
            else if (c == '(' || c == '[')
            {
                depth++;
            }
            else if (c == ')' || c == ']')
            {
                depth--;
                if (depth == 0)
                    closed = true;
            }
        }

        return depth == 0 && text.Length > 0;
    }
}

////////// ////////// ////////// ////////// //////////

// A text that has holes: $0, $1 ... are the nodes that are given, $$ is a $. The hole takes the text of its node, in brackets when its operator needs them.
public sealed class TemplateNode : SyntaxNode
{
    public readonly String Pattern;
    private readonly SyntaxNode[] __arguments;
    private readonly Boolean __isStatement;

    internal TemplateNode(String pattern, SyntaxNode[] arguments, Boolean isStatement) : base(SyntaxKind.Template)
    {
        Pattern = pattern;
        __arguments = arguments;
        __isStatement = isStatement;

        // The holes are checked now: a hole that has no node is an error of the language, not of the code that it makes.
        Int32 k = 0;
        while (k < pattern.Length)
        {
            if (pattern[k] != '$')
            {
                k++;
                continue;
            }

            if (k + 1 < pattern.Length && pattern[k + 1] == '$')
            {
                k += 2;
                continue;
            }

            Int32 start = k + 1;
            Int32 end = start;
            while (end < pattern.Length && pattern[end] >= '0' && pattern[end] <= '9')
                end++;

            if (end == start)
                throw new ArgumentException("the template '" + pattern + "' has a $ that is not a hole: $0, $1 ... (or $$)");

            Int32 index = Int32.Parse(pattern.Substring(start, end - start));
            if (index >= arguments.Length)
                throw new ArgumentException("the template '" + pattern + "' has the hole $" + index + ", but " + arguments.Length + " nodes are given");

            k = end;
        }
    }

    public override SyntaxNode[] Children => __arguments;

    public override Boolean IsStatement => __isStatement;

    public override String Language => "csharp";

    // A hole that stands alone between `(` or `,` and `,` or `)` is an argument: it needs no brackets of its own.
    private Boolean __IsArgumentHole(Int32 start, Int32 end)
    {
        Int32 before = start - 1;
        while (before >= 0 && Pattern[before] == ' ')
            before--;

        Int32 after = end;
        while (after < Pattern.Length && Pattern[after] == ' ')
            after++;

        if (before < 0 || after >= Pattern.Length)
            return false;

        Char b = Pattern[before];
        Char a = Pattern[after];
        return (b == '(' || b == ',') && (a == ',' || a == ')');
    }



    public override String ToCode()
    {
        StringBuilder builder = new StringBuilder();
        Int32 k = 0;

        while (k < Pattern.Length)
        {
            Char c = Pattern[k];
            if (c != '$')
            {
                builder.Append(c);
                k++;
                continue;
            }

            if (Pattern[k + 1] == '$')
            {
                builder.Append('$');
                k += 2;
                continue;
            }

            Int32 start = k + 1;
            Int32 end = start;
            while (end < Pattern.Length && Pattern[end] >= '0' && Pattern[end] <= '9')
                end++;

            SyntaxNode argument = __arguments[Int32.Parse(Pattern.Substring(start, end - start))];

            // A statement is written as it is, an expression has brackets when it is not one element (the template does not know the operators around it).
            if (argument.IsStatement)
                builder.Append(SyntaxNode.TextOfStatement(argument));
            else if (__IsArgumentHole(k, end))
                builder.Append(argument.Operand(SyntaxPrecedence.Assignment));
            else
                builder.Append(argument.Operand(SyntaxPrecedence.Unary + 1));

            k = end;
        }

        return builder.ToString();
    }

    // The text of a template is taken as one element only when it is one: the others have brackets where they are operands.
    internal override Int32 Precedence => 0;
}

////////// ////////// ////////// ////////// //////////
// The expressions

public sealed class NameNode : SyntaxNode
{
    public readonly String Name;

    internal NameNode(String name) : base(SyntaxKind.Name)
    {
        Name = name;
    }

    // A name that is a keyword has @ before it: a.b.c is written part by part.
    public override String ToCode()
    {
        StringBuilder builder = new StringBuilder();
        Int32 start = 0;

        for (Int32 k = 0; k <= Name.Length; k++)
        {
            if (k < Name.Length && Name[k] != '.')
                continue;

            if (start > 0)
                builder.Append('.');

            builder.Append(CSharp.Identifier(Name.Substring(start, k - start)));
            start = k + 1;
        }

        return builder.ToString();
    }
}

public sealed class LiteralNode : SyntaxNode
{
    private readonly String __text;

    internal LiteralNode(String text) : base(SyntaxKind.Literal)
    {
        __text = text;
    }

    public override String ToCode() => __text;
}

public sealed class MemberNode : SyntaxNode
{
    public readonly SyntaxNode Target;
    public readonly String Name;

    internal MemberNode(SyntaxNode target, String name) : base(SyntaxKind.Member)
    {
        Target = target;
        Name = name;
    }

    public override SyntaxNode[] Children => new SyntaxNode[] { Target };

    public override String ToCode() => Target.Operand(SyntaxPrecedence.Primary) + "." + CSharp.Identifier(Name);
}

public sealed class CallNode : SyntaxNode
{
    public readonly SyntaxNode Target;
    private readonly SyntaxNode[] __arguments;

    internal CallNode(SyntaxNode target, SyntaxNode[] arguments) : base(SyntaxKind.Call)
    {
        Target = target;
        __arguments = arguments;
    }

    public SyntaxNode[] Arguments => __arguments;

    public override SyntaxNode[] Children
    {
        get
        {
            SyntaxNode[] nodes = new SyntaxNode[__arguments.Length + 1];
            nodes[0] = Target;
            for (Int32 k = 0; k < __arguments.Length; k++)
                nodes[k + 1] = __arguments[k];

            return nodes;
        }
    }

    public override String ToCode() => Target.Operand(SyntaxPrecedence.Primary) + "(" + SyntaxNode.List(__arguments) + ")";
}

public sealed class IndexNode : SyntaxNode
{
    public readonly SyntaxNode Target;
    private readonly SyntaxNode[] __indexes;

    internal IndexNode(SyntaxNode target, SyntaxNode[] indexes) : base(SyntaxKind.Index)
    {
        Target = target;
        __indexes = indexes;
    }

    public override SyntaxNode[] Children
    {
        get
        {
            SyntaxNode[] nodes = new SyntaxNode[__indexes.Length + 1];
            nodes[0] = Target;
            for (Int32 k = 0; k < __indexes.Length; k++)
                nodes[k + 1] = __indexes[k];

            return nodes;
        }
    }

    public override String ToCode() => Target.Operand(SyntaxPrecedence.Primary) + "[" + SyntaxNode.List(__indexes) + "]";
}

public sealed class UnaryNode : SyntaxNode
{
    public readonly String Operator;
    public readonly SyntaxNode Argument;

    internal UnaryNode(String op, SyntaxNode operand) : base(SyntaxKind.Unary)
    {
        Operator = op;
        Argument = operand;
    }

    public override SyntaxNode[] Children => new SyntaxNode[] { Argument };

    // - -x is written with a space (--x is another operator).
    public override String ToCode()
    {
        String text = Argument.Operand(SyntaxPrecedence.Unary);
        String space = (Operator == "-" || Operator == "+") && text.Length > 0 && text[0] == Operator[0]? " " : "";
        return Operator + space + text;
    }

    internal override Int32 Precedence => SyntaxPrecedence.Unary;
}

public sealed class BinaryNode : SyntaxNode
{
    public readonly SyntaxNode Left;
    public readonly String Operator;
    public readonly SyntaxNode Right;

    internal BinaryNode(SyntaxNode left, String op, SyntaxNode right) : base(SyntaxKind.Binary)
    {
        Left = left;
        Operator = op;
        Right = right;
    }

    public override SyntaxNode[] Children => new SyntaxNode[] { Left, Right };

    // The right operand of the operators that are evaluated from the left has brackets when its precedence is the same one: a - (b - c).
    public override String ToCode()
    {
        Int32 precedence = SyntaxPrecedence.OfBinary(Operator);
        return Left.Operand(precedence) + " " + Operator + " " + Right.Operand(precedence + 1);
    }

    internal override Int32 Precedence => SyntaxPrecedence.OfBinary(Operator);
}

public sealed class AssignNode : SyntaxNode
{
    public readonly SyntaxNode Target;
    public readonly String Operator;
    public readonly SyntaxNode Value;

    internal AssignNode(SyntaxNode target, String op, SyntaxNode value) : base(SyntaxKind.Assign)
    {
        Target = target;
        Operator = op;
        Value = value;
    }

    public override SyntaxNode[] Children => new SyntaxNode[] { Target, Value };

    public override String ToCode() => Target.Operand(SyntaxPrecedence.Conditional) + " " + Operator + " " + Value.Operand(SyntaxPrecedence.Assignment);

    internal override Int32 Precedence => SyntaxPrecedence.Assignment;
}

public sealed class ConditionalNode : SyntaxNode
{
    public readonly SyntaxNode Condition;
    public readonly SyntaxNode WhenTrue;
    public readonly SyntaxNode WhenFalse;

    internal ConditionalNode(SyntaxNode condition, SyntaxNode whenTrue, SyntaxNode whenFalse) : base(SyntaxKind.Conditional)
    {
        Condition = condition;
        WhenTrue = whenTrue;
        WhenFalse = whenFalse;
    }

    public override SyntaxNode[] Children => new SyntaxNode[] { Condition, WhenTrue, WhenFalse };

    public override String ToCode() =>
        Condition.Operand(SyntaxPrecedence.Coalesce) + " ? " + WhenTrue.Operand(SyntaxPrecedence.Assignment) + " : " + WhenFalse.Operand(SyntaxPrecedence.Conditional);

    internal override Int32 Precedence => SyntaxPrecedence.Conditional;
}

public sealed class ParenNode : SyntaxNode
{
    public readonly SyntaxNode Inner;

    internal ParenNode(SyntaxNode inner) : base(SyntaxKind.Paren)
    {
        Inner = inner;
    }

    public override SyntaxNode[] Children => new SyntaxNode[] { Inner };

    public override String ToCode() => "(" + Inner.ToCode() + ")";
}

public sealed class LambdaNode : SyntaxNode
{
    private readonly String[] __parameters;
    public readonly SyntaxNode Body;

    internal LambdaNode(String[] parameters, SyntaxNode body) : base(SyntaxKind.Lambda)
    {
        __parameters = parameters;
        Body = body;
    }

    public override SyntaxNode[] Children => new SyntaxNode[] { Body };

    // The body is an expression, or a block of statements.
    public override String ToCode()
    {
        String head = __parameters.Length == 1? CSharp.Identifier(__parameters[0]) : "(" + String.Join(", ", __Names()) + ")";
        String body = Body.IsStatement? SyntaxNode.TextOfStatement(Body) : Body.Operand(SyntaxPrecedence.Assignment);

        return head + " => " + body;
    }

    private String[] __Names()
    {
        String[] names = new String[__parameters.Length];
        for (Int32 k = 0; k < names.Length; k++)
            names[k] = CSharp.Identifier(__parameters[k]);

        return names;
    }

    internal override Int32 Precedence => SyntaxPrecedence.Assignment;
}

public sealed class CastNode : SyntaxNode
{
    public readonly String Type;
    public readonly SyntaxNode Argument;

    internal CastNode(String type, SyntaxNode operand) : base(SyntaxKind.Cast)
    {
        Type = type;
        Argument = operand;
    }

    public override SyntaxNode[] Children => new SyntaxNode[] { Argument };

    public override String ToCode() => "(" + Type + ")" + Argument.Operand(SyntaxPrecedence.Unary);

    internal override Int32 Precedence => SyntaxPrecedence.Unary;
}

public sealed class NewNode : SyntaxNode
{
    public readonly String Type;
    private readonly SyntaxNode[] __arguments;

    internal NewNode(String type, SyntaxNode[] arguments) : base(SyntaxKind.New)
    {
        Type = type;
        __arguments = arguments;
    }

    public override SyntaxNode[] Children => __arguments;

    public override String ToCode() => "new " + Type + "(" + SyntaxNode.List(__arguments) + ")";
}

////////// ////////// ////////// ////////// //////////
// The statements

public sealed class ExpressionStatementNode : SyntaxNode
{
    public readonly SyntaxNode Expression;

    internal ExpressionStatementNode(SyntaxNode expression) : base(SyntaxKind.ExpressionStatement)
    {
        Expression = expression;
    }

    public override Boolean IsStatement => true;

    public override SyntaxNode[] Children => new SyntaxNode[] { Expression };

    public override String ToCode() => SyntaxNode.TextOfStatement(this);

    internal override Void Write(CodeWriter writer)
    {
        writer.Line(Expression.ToCode() + ";");
    }
}

public sealed class LocalNode : SyntaxNode
{
    public readonly String Type;
    public readonly String Name;
    public readonly SyntaxNode? Initializer;

    internal LocalNode(String type, String name, SyntaxNode? initializer) : base(SyntaxKind.Local)
    {
        Type = type;
        Name = name;
        Initializer = initializer;
    }

    public override Boolean IsStatement => true;

    public override SyntaxNode[] Children => Initializer == null? new SyntaxNode[0] : new SyntaxNode[] { Initializer };

    public override String ToCode() => SyntaxNode.TextOfStatement(this);

    internal override Void Write(CodeWriter writer)
    {
        String text = Type + " " + CSharp.Identifier(Name);
        if (Initializer != null)
            text += " = " + Initializer.Operand(SyntaxPrecedence.Assignment);

        writer.Line(text + ";");
    }
}

public sealed class IfNode : SyntaxNode
{
    public readonly SyntaxNode Condition;
    public readonly SyntaxNode Then;
    public readonly SyntaxNode? Else;

    internal IfNode(SyntaxNode condition, SyntaxNode then, SyntaxNode? otherwise) : base(SyntaxKind.If)
    {
        Condition = condition;
        Then = then;
        Else = otherwise;
    }

    public override Boolean IsStatement => true;

    public override SyntaxNode[] Children => Else == null? new SyntaxNode[] { Condition, Then } : new SyntaxNode[] { Condition, Then, Else };

    public override String ToCode() => SyntaxNode.TextOfStatement(this);

    internal override Void Write(CodeWriter writer)
    {
        writer.Line("if (" + Condition.ToCode() + ")");
        SyntaxNode.WriteBody(writer, Then);

        if (Else != null)
        {
            writer.Line("else");
            SyntaxNode.WriteBody(writer, Else);
        }
    }
}

public sealed class WhileNode : SyntaxNode
{
    public readonly SyntaxNode Condition;
    public readonly SyntaxNode Body;

    internal WhileNode(SyntaxNode condition, SyntaxNode body) : base(SyntaxKind.While)
    {
        Condition = condition;
        Body = body;
    }

    public override Boolean IsStatement => true;

    public override SyntaxNode[] Children => new SyntaxNode[] { Condition, Body };

    public override String ToCode() => SyntaxNode.TextOfStatement(this);

    internal override Void Write(CodeWriter writer)
    {
        writer.Line("while (" + Condition.ToCode() + ")");
        SyntaxNode.WriteBody(writer, Body);
    }
}

public sealed class ForeachNode : SyntaxNode
{
    public readonly String Type;
    public readonly String Name;
    public readonly SyntaxNode Source;
    public readonly SyntaxNode Body;

    internal ForeachNode(String type, String name, SyntaxNode source, SyntaxNode body) : base(SyntaxKind.Foreach)
    {
        Type = type;
        Name = name;
        Source = source;
        Body = body;
    }

    public override Boolean IsStatement => true;

    public override SyntaxNode[] Children => new SyntaxNode[] { Source, Body };

    public override String ToCode() => SyntaxNode.TextOfStatement(this);

    internal override Void Write(CodeWriter writer)
    {
        writer.Line("foreach (" + Type + " " + CSharp.Identifier(Name) + " in " + Source.ToCode() + ")");
        SyntaxNode.WriteBody(writer, Body);
    }
}

public sealed class ReturnNode : SyntaxNode
{
    public readonly SyntaxNode? Value;

    internal ReturnNode(SyntaxNode? value) : base(SyntaxKind.Return)
    {
        Value = value;
    }

    public override Boolean IsStatement => true;

    public override SyntaxNode[] Children => Value == null? new SyntaxNode[0] : new SyntaxNode[] { Value };

    public override String ToCode() => SyntaxNode.TextOfStatement(this);

    internal override Void Write(CodeWriter writer)
    {
        writer.Line(Value == null? "return;" : "return " + Value.ToCode() + ";");
    }
}

public sealed class ThrowNode : SyntaxNode
{
    public readonly SyntaxNode Value;

    internal ThrowNode(SyntaxNode value) : base(SyntaxKind.Throw)
    {
        Value = value;
    }

    public override Boolean IsStatement => true;

    public override SyntaxNode[] Children => new SyntaxNode[] { Value };

    public override String ToCode() => SyntaxNode.TextOfStatement(this);

    internal override Void Write(CodeWriter writer)
    {
        writer.Line("throw " + Value.ToCode() + ";");
    }
}

public sealed class BlockNode : SyntaxNode
{
    private readonly SyntaxNode[] __statements;

    internal BlockNode(SyntaxNode[] statements) : base(SyntaxKind.Block)
    {
        __statements = statements;
    }

    public SyntaxNode[] Statements => __statements;

    public override Boolean IsStatement => true;

    public override SyntaxNode[] Children => __statements;

    public override String ToCode() => SyntaxNode.TextOfStatement(this);

    internal override Void Write(CodeWriter writer)
    {
        writer.Open("");

        for (Int32 k = 0; k < __statements.Length; k++)
            __statements[k].Write(writer);

        writer.Close();
    }
}

////////// ////////// ////////// ////////// //////////

// The methods that make the nodes.
public static class Ast
{
    ////////// The code that is written

    // The code of C# as it is written (an expression).
    public static SyntaxNode Raw(String text) => new RawCode("csharp", text, false);

    // The code of C# as it is written (statements).
    public static SyntaxNode RawStatement(String text) => new RawCode("csharp", text, true);

    // The code of the language as it is written: the compiler translates it with the language.
    public static SyntaxNode Raw(String language, String text) => new RawCode(language, text, false);

    public static SyntaxNode RawStatement(String language, String text) => new RawCode(language, text, true);

    // The code of C# that the tree has at the element: its text (an expression, or a type).
    public static SyntaxNode Code(ParseElement element) => Raw(element.Text);

    public static SyntaxNode Code(ParseNode node) => Raw(node.Text);

    public static SyntaxNode Code(ParseToken token) => Raw(token.Text);

    // A type, as C# writes it: List<Int32>, Int32[].
    public static SyntaxNode Type(String text) => Raw(text);

    ////////// The templates

    // An expression of C# with holes: Expr("System.Math.Pow($0, $1)", a, b).
    public static SyntaxNode Expr(String pattern, params SyntaxNode[] arguments) => new TemplateNode(pattern, arguments, false);

    // Statements of C# with holes: Stmt("$0 = $1;", target, value).
    public static SyntaxNode Stmt(String pattern, params SyntaxNode[] arguments) => new TemplateNode(pattern, arguments, true);

    ////////// The expressions

    // A name, or names with points: x, System.Math.
    public static SyntaxNode Name(String name) => new NameNode(name);

    public static SyntaxNode Literal(String value) => new LiteralNode(CSharp.Literal(value));

    public static SyntaxNode Literal(Char value) => new LiteralNode(CSharp.Literal(value));

    public static SyntaxNode Literal(Boolean value) => new LiteralNode(CSharp.Literal(value));

    public static SyntaxNode Literal(Int32 value) => new LiteralNode(CSharp.Literal(value));

    public static SyntaxNode Literal(Int64 value) => new LiteralNode(CSharp.Literal(value));

    public static SyntaxNode Literal(Double value) => new LiteralNode(CSharp.Literal(value));

    public static SyntaxNode Null() => new LiteralNode("null");

    public static SyntaxNode Member(SyntaxNode target, String name) => new MemberNode(target, name);

    public static SyntaxNode Call(SyntaxNode target, params SyntaxNode[] arguments) => new CallNode(target, arguments);

    public static SyntaxNode Index(SyntaxNode target, params SyntaxNode[] indexes) => new IndexNode(target, indexes);

    // A unary operator: - ! ~ ++ -- .
    public static SyntaxNode Unary(String op, SyntaxNode operand) => new UnaryNode(op, operand);

    // A binary operator: + - * / % << >> < > <= >= == != & ^ | && || ?? .
    public static SyntaxNode Binary(SyntaxNode left, String op, SyntaxNode right)
    {
        if (SyntaxPrecedence.OfBinary(op) == 0)
            throw new ArgumentException("'" + op + "' is not a binary operator");

        return new BinaryNode(left, op, right);
    }

    // An assignment: = += -= ...
    public static SyntaxNode Assign(SyntaxNode target, SyntaxNode value) => new AssignNode(target, "=", value);

    public static SyntaxNode Assign(SyntaxNode target, String op, SyntaxNode value)
    {
        if (!SyntaxPrecedence.IsAssignment(op))
            throw new ArgumentException("'" + op + "' is not an assignment operator");

        return new AssignNode(target, op, value);
    }

    public static SyntaxNode Conditional(SyntaxNode condition, SyntaxNode whenTrue, SyntaxNode whenFalse) => new ConditionalNode(condition, whenTrue, whenFalse);

    // The brackets that the code has in the source (the others are put where they are needed).
    public static SyntaxNode Paren(SyntaxNode inner) => new ParenNode(inner);

    // A lambda: the body is an expression, or a block.
    public static SyntaxNode Lambda(String[] parameters, SyntaxNode body) => new LambdaNode(parameters, body);

    public static SyntaxNode Cast(String type, SyntaxNode operand) => new CastNode(type, operand);

    public static SyntaxNode New(String type, params SyntaxNode[] arguments) => new NewNode(type, arguments);

    ////////// The statements

    public static SyntaxNode ExpressionStatement(SyntaxNode expression) => new ExpressionStatementNode(expression);

    // A variable: Local("Int32", "x", Ast.Literal(1)), or without a value.
    public static SyntaxNode Local(String type, String name, SyntaxNode? initializer) => new LocalNode(type, name, initializer);

    public static SyntaxNode Local(String type, String name) => new LocalNode(type, name, null);

    public static SyntaxNode If(SyntaxNode condition, SyntaxNode then) => new IfNode(condition, then, null);

    public static SyntaxNode If(SyntaxNode condition, SyntaxNode then, SyntaxNode otherwise) => new IfNode(condition, then, otherwise);

    public static SyntaxNode While(SyntaxNode condition, SyntaxNode body) => new WhileNode(condition, body);

    public static SyntaxNode Foreach(String type, String name, SyntaxNode source, SyntaxNode body) => new ForeachNode(type, name, source, body);

    public static SyntaxNode Return() => new ReturnNode(null);

    public static SyntaxNode Return(SyntaxNode value) => new ReturnNode(value);

    public static SyntaxNode Throw(SyntaxNode value) => new ThrowNode(value);

    public static SyntaxNode Block(params SyntaxNode[] statements) => new BlockNode(statements);
}
