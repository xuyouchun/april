/*
 *  System.dll
 *
 *  CSharp: the text of C# that a language writes (System.Compiler.Languages). The methods make the small parts that every language writes by hand:
 *  the literals with their escapes, the names that are keywords, the calls, the lambdas, the casts. They do not check the text that they are given:
 *  the compiler reads what Translate returns, and tells what is wrong in it.
 *
 *      String call = CSharp.Call("System.Math.Max", CSharp.Literal(1), CSharp.Literal("a\n"));      // System.Math.Max(1, "a\n")
 *      String add = CSharp.Lambda(new String[] { "x", "y" }, CSharp.Binary("x", "+", "y"));          // (x, y) => (x + y)
 */

using Text;

namespace Compiler.Languages;

////////// ////////// ////////// ////////// //////////

public static class CSharp
{
    private static readonly String[] __keywords = new String[]
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue", "decimal", "default",
        "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto",
        "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out",
        "override", "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc",
        "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort",
        "using", "virtual", "void", "volatile", "while",
    };

    // Whether the word is a keyword of C# (a name that is one must be written with @).
    public static Boolean IsKeyword(String word)
    {
        for (Int32 k = 0; k < __keywords.Length; k++)
        {
            if (__keywords[k] == word)
                return true;
        }

        return false;
    }

    // Whether the text is a name: a letter or _, then letters, digits and _ (a name that has @ before it is one too).
    public static Boolean IsIdentifier(String text)
    {
        Int32 start = text.Length > 0 && text[0] == '@'? 1 : 0;
        if (text.Length == start)
            return false;

        for (Int32 k = start; k < text.Length; k++)
        {
            Char c = text[k];
            Boolean letter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_' || c > 127;
            Boolean digit = c >= '0' && c <= '9';

            if (!letter && !(digit && k > start))
                return false;
        }

        return true;
    }

    // The name as the code can write it: a keyword has @ before it. It is an error when the text is not a name.
    public static String Identifier(String name)
    {
        if (!IsIdentifier(name))
            throw new ArgumentException("'" + name + "' is not a name");

        if (name[0] != '@' && IsKeyword(name))
            return "@" + name;

        return name;
    }

    ////////// ////////// ////////// ////////// //////////
    // The literals

    // A text: between quotes, with the escapes.
    public static String Literal(String value)
    {
        StringBuilder builder = new StringBuilder();
        builder.Append('"');

        for (Int32 k = 0; k < value.Length; k++)
            __AppendEscaped(builder, value[k], '"');

        builder.Append('"');
        return builder.ToString();
    }

    // A character: between apostrophes, with the escapes.
    public static String Literal(Char value)
    {
        StringBuilder builder = new StringBuilder();
        builder.Append('\'');
        __AppendEscaped(builder, value, '\'');
        builder.Append('\'');
        return builder.ToString();
    }

    public static String Literal(Boolean value) => value? "true" : "false";

    public static String Literal(Int32 value) => value < 0? "(" + value + ")" : value.ToString();

    // An Int64: the suffix L tells the type.
    public static String Literal(Int64 value) => value < 0? "(" + value + "L)" : value + "L";

    // A Double: the digits that read back the same value, and a point or an exponent so it is not an integer.
    public static String Literal(Double value)
    {
        if (Double.IsNaN(value))
            return "System.Double.NaN";

        if (Double.IsPositiveInfinity(value))
            return "System.Double.PositiveInfinity";

        if (Double.IsNegativeInfinity(value))
            return "System.Double.NegativeInfinity";

        String text = value.ToString("R");
        if (text.IndexOf('.') < 0 && text.IndexOf('E') < 0 && text.IndexOf('e') < 0)
            text += ".0";

        return value < 0? "(" + text + ")" : text;
    }

    public static String Null => "null";

    private static Void __AppendEscaped(StringBuilder builder, Char c, Char quote)
    {
        if (c == '\\')
            builder.Append("\\\\");
        else if (c == quote)
            builder.Append('\\').Append(c);
        else if (c == '\n')
            builder.Append("\\n");
        else if (c == '\r')
            builder.Append("\\r");
        else if (c == '\t')
            builder.Append("\\t");
        else if (c == '\0')
            builder.Append("\\0");
        else if (c < ' ')
            builder.Append("\\u").Append(((Int32)c).ToString("X4"));
        else
            builder.Append(c);
    }

    ////////// ////////// ////////// ////////// //////////
    // The expressions

    // The expression in brackets.
    public static String Paren(String expression) => "(" + expression + ")";

    // target.name
    public static String Member(String target, String name) => target + "." + name;

    // target(a, b)
    public static String Call(String target, String[] arguments) => target + "(" + String.Join(", ", arguments) + ")";

    public static String Call(String target) => target + "()";

    public static String Call(String target, String argument) => target + "(" + argument + ")";

    public static String Call(String target, String first, String second) => target + "(" + first + ", " + second + ")";

    // target<A, B>
    public static String Generic(String target, String[] types) => target + "<" + String.Join(", ", types) + ">";

    // target[a, b]
    public static String Index(String target, String[] indexes) => target + "[" + String.Join(", ", indexes) + "]";

    public static String Index(String target, String index) => target + "[" + index + "]";

    // (type)expression
    public static String Cast(String type, String expression) => "((" + type + ")" + expression + ")";

    // (left op right)
    public static String Binary(String left, String op, String right) => "(" + left + " " + op + " " + right + ")";

    // (op operand)
    public static String Unary(String op, String operand) => "(" + op + operand + ")";

    // (condition ? yes : no)
    public static String Conditional(String condition, String yes, String no) => "(" + condition + " ? " + yes + " : " + no + ")";

    // (a, b): a tuple.
    public static String Tuple(String[] items) => "(" + String.Join(", ", items) + ")";

    // new type[] { a, b }
    public static String NewArray(String type, String[] items) => "new " + type + "[] { " + String.Join(", ", items) + " }";

    // new type(a, b)
    public static String New(String type, String[] arguments) => "new " + type + "(" + String.Join(", ", arguments) + ")";

    // (x, y) => body
    public static String Lambda(String[] parameters, String body)
    {
        if (parameters.Length == 1)
            return "(" + parameters[0] + " => " + body + ")";

        return "((" + String.Join(", ", parameters) + ") => " + body + ")";
    }

    // () => { statements }
    public static String LambdaBlock(String[] parameters, String statements) => "((" + String.Join(", ", parameters) + ") => { " + statements + " })";

    // The texts that are joined with the separator.
    public static String Join(String separator, String[] items) => String.Join(separator, items);
}
