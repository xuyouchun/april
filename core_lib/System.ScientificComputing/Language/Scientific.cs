/*
 *  System.ScientificComputing.dll
 *
 *  Scientific: the helpers that the actions of the language `sci` (Language/Scientific.dialect) call. The compiler turns the dialect into the class `Scientific`,
 *  which is partial: this is the other part of it. A helper builds the C# text of a block (Sci, Chain, Block, ...), and it tells a mistake of the code with Fail.
 */

import System;

using System;
using System.Collections;

namespace System.ScientificComputing;

public partial class Scientific
{
    // The functions of the language, as the code writes them (in lower case); the method of Sci that a name calls is MethodOf(name).
    static HashSet<String> __functions = new HashSet<String>(new String[] {
        "sin", "cos", "tan", "asin", "acos", "atan", "sinh", "cosh", "tanh", "exp", "log", "log2", "log10", "sqrt", "abs", "floor", "ceil", "round",
        "atan2", "sum", "mean", "min", "max", "norm", "dot", "det", "inv", "trace", "solve", "transpose", "rows", "cols", "len",
        "zeros", "ones", "eye", "linspace", "range", "print", "copy",
        "any", "all", "find", "isequal",
        "real", "imag", "conj", "arg", "complex", "fft", "ifft"
    });

    // The method of Sci for a function of the language: the name with its first letter in upper case (zeros is Zeros); a few have another one (isequal is IsEqual,
    // as the words are written apart in C#; complex is MakeComplex, as Complex is the type).
    static String MethodOf(String name)
    {
        switch (name)
        {
            case "linspace":
                return "LinSpace";

            case "isequal":
                return "IsEqual";

            case "complex":
                return "MakeComplex";

            default:
                return name.Substring(0, 1).ToUpper() + name.Substring(1);
        }
    }

    // The type of a param or of a result: num (Double), array, complex, carray (an array of Complex), and void for a result.
    static String Type(String name, Boolean result)
    {
        if (name == "num")
            return "System.Double";

        if (name == "array")
            return "System.ScientificComputing.NDArray<System.Double>";

        if (name == "complex")
            return "System.Numerics.Complex";

        if (name == "carray")
            return "System.ScientificComputing.NDArray<System.Numerics.Complex>";

        if (name == "void" && result)
            return "void";

        return null;
    }

    // A call of a method of Sci.
    static String Sci(String method, String a)
    {
        return "System.ScientificComputing.Sci." + method + "(" + a + ")";
    }

    static String Sci(String method, String a, String b)
    {
        return "System.ScientificComputing.Sci." + method + "(" + a + ", " + b + ")";
    }

    static String Sci(String method, String[] args)
    {
        return "System.ScientificComputing.Sci." + method + "(" + String.Join(", ", args) + ")";
    }

    // A[i, j]: `end` in an index is the size of its dimension of the array.
    static String Indexed(String array, String[] indexes)
    {
        return Sci("Index", array + ", " + String.Join(", ", Ends(array, indexes)));
    }

    static String[] Ends(String array, String[] indexes)
    {
        String[] result = new String[indexes.Length];

        for (Int32 k = 0; k < indexes.Length; k++)
        {
            String size = "System.ScientificComputing.Sci.Dim(" + array + ", " + k + ".0, " + indexes.Length + ".0)";
            result[k] = indexes[k].Replace("@end", size);
        }

        return result;
    }

    static Boolean IsName(String text)
    {
        if (text.Length == 0)
            return false;

        for (Int32 k = 0; k < text.Length; k++)
        {
            Char c = text[k];
            Boolean letter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
            Boolean digit = c >= '0' && c <= '9';

            if (!letter && !(digit && k > 0))
                return false;
        }

        return true;
    }

    // `end` is the size of the array that is indexed: the array is written twice, so it has to be a name (`@base` is where the array is).
    static Boolean NeedsName(String primary, String[] suffixes)
    {
        String text = primary;

        for (Int32 k = 0; k < suffixes.Length; k++)
        {
            if (suffixes[k].IndexOf("Sci.Dim(@base") >= 0 && !IsName(text))
                return true;

            text = suffixes[k].Replace("@base", text);
        }

        return false;
    }

    static String Chain(String primary, String[] suffixes)
    {
        String text = primary;

        for (Int32 k = 0; k < suffixes.Length; k++)
            text = suffixes[k].Replace("@base", text);

        return text;
    }

    // A number is a Double: 1 is 1.0.
    static String Number(String text)
    {
        if (text.IndexOf('.') >= 0 || text.IndexOf('e') >= 0 || text.IndexOf('E') >= 0)
            return text;

        return text + ".0";
    }

    // sin(x): the function of the library; a name that is not one is a call of the host.
    static String Call(String name, String[] args)
    {
        if (__functions.Contains(name))
            return Sci(MethodOf(name), args);

        return name + "(" + String.Join(", ", args) + ")";
    }

    // `break;` and `continue;` are written as `@break;` and `@continue;` until a loop has them: the body of a loop makes them the statements of C#, and
    // what a block still has of them at its end is outside of any loop.
    static String Loop(String[] body)
    {
        return String.Join(" ", body).Replace("@break;", "break;").Replace("@continue;", "continue;");
    }

    static Boolean Contains(String name)
    {
        return __functions.Contains(name);
    }

    // A function of the block: a local function of C# (it sees the variables of the block and of the host, and it can call itself). Its `return` is the one of C#; the
    // `break` and the `continue` of its body are those of its loops.
    static String Function(String name, String[] parameters, String result, String[] body, String unused)
    {
        String text = String.Join(" ", body);
        if (text.IndexOf("@break;") >= 0 || text.IndexOf("@continue;") >= 0)
            return Fail("break and continue are for the statements of a for or a while");

        return (result == null ? "System.Double" : result) + " " + name + "(" + String.Join(", ", parameters) + ") { " + text.Replace("@return", "return") + " }";
    }

    // The statements run in a function that is called at once: the variables of the host are its variables, and its last expression is the value of the block.
    static String Block(String[] statements, String last)
    {
        if (statements.Length == 0)
        {
            if (last == null)
                return Fail("the code is empty");

            if (last.IndexOf("@end") >= 0)
                return Fail("end is for the indexes: A[end - 1]");

            return last;
        }

        String text = String.Join(" ", statements);
        if (text.IndexOf("@end") >= 0 || (last != null && last.IndexOf("@end") >= 0))
            return Fail("end is for the indexes: A[end - 1]");

        if (text.IndexOf("@break;") >= 0 || text.IndexOf("@continue;") >= 0)
            return Fail("break and continue are for the statements of a for or a while");

        // `return x;` is the value of the block: the end of the block has to have one too.
        if (last == null && text.IndexOf("@return ") >= 0)
            return Fail("a block that returns a value ends with an expression");

        text = "(() => { " + text.Replace("@return", "return");

        if (last != null)
            text += " return " + last + ";";

        return text + " })()";
    }

    // The items of a row are side by side: HCat of their values (V makes a vector of a number).
    static String Row(String[] items)
    {
        String[] values = new String[items.Length];
        for (Int32 k = 0; k < items.Length; k++)
            values[k] = Sci("V", items[k]);

        return Sci("HCat", values);
    }

    // [1, 2, 3] is a vector, [1, 2; 3, 4] a matrix, [A, B] and [A; B] put the matrices side by side and one under the other.
    static String Matrix(String[] rows)
    {
        if (rows.Length == 1)
            return rows[0];

        return Sci("VCat", rows);
    }
}
