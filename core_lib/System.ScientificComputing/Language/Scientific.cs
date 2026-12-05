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
        "real", "imag", "conj", "arg", "complex", "fft", "ifft",
        "prod", "cumsum", "cumprod", "diff", "sort", "argmax", "argmin", "var", "std", "median", "cov", "corr", "sign", "mod",
        "reshape", "diag", "kron", "outer", "cross", "eig", "eigsym", "svd", "rank", "cond", "pinv", "lstsq", "chol", "expm", "sqrtm",
        "polyfit", "polyval", "roots", "interp", "trapz", "seed", "rand", "randn",
        "quad", "simpson", "romberg", "fzero", "bisect", "newton", "secant", "fmin", "deriv", "deriv2", "grad", "jacobian", "fminsearch", "fminunc", "lsqnonlin",
        "ode", "odestiff", "qr", "lu", "meshgrid", "gamma", "gammaln", "digamma", "erf", "erfc", "erfinv", "expm1", "factorial", "nchoosek", "beta", "gammainc", "betainc",
        "besselj", "bessely", "besseli", "besselk", "fft2", "ifft2", "conv", "fftfreq", "dct", "idct", "hann", "hamming", "blackman",
        "sparse", "speye", "full", "nnz", "cg", "bicgstab"
    });

    // The method of Sci for a function of the language: the name with its first letter in upper case (zeros is Zeros); a few have another one (isequal is IsEqual,
    // as the words are written apart in C#; complex is MakeComplex, as Complex is the type; cumsum is CumSum, trapz is Trapezoid, ...).
    static String MethodOf(String name)
    {
        return (__numerics.Contains(name) ? "SciNumerics." : "") + __Pascal(name);
    }

    static String __Pascal(String name)
    {
        switch (name)
        {
            case "linspace":
                return "LinSpace";

            case "isequal":
                return "IsEqual";

            case "complex":
                return "MakeComplex";

            case "cumsum":
                return "CumSum";

            case "cumprod":
                return "CumProd";

            case "argmax":
                return "ArgMax";

            case "argmin":
                return "ArgMin";

            case "eigsym":
                return "EigSym";

            case "lstsq":
                return "LeastSquares";

            case "polyfit":
                return "PolyFit";

            case "polyval":
                return "PolyVal";

            case "trapz":
                return "Trapezoid";

            case "randn":
                return "RandN";

            case "speye":
                return "SpEye";

            case "bicgstab":
                return "BiCgStab";

            case "fzero":
                return "FZero";

            case "fmin":
                return "FMin";

            case "fminsearch":
                return "FMinSearch";

            case "fminunc":
                return "FMinUnc";

            case "lsqnonlin":
                return "LsqNonlin";

            case "odestiff":
                return "OdeStiff";

            case "meshgrid":
                return "MeshGrid";

            case "gammaln":
                return "GammaLn";

            case "erfinv":
                return "ErfInv";

            case "gammainc":
                return "GammaInc";

            case "betainc":
                return "BetaInc";

            case "besselj":
                return "BesselJ";

            case "bessely":
                return "BesselY";

            case "besseli":
                return "BesselI";

            case "besselk":
                return "BesselK";

            case "ifft2":
                return "IFft2";

            case "fftfreq":
                return "FftFreq";

            case "idct":
                return "IDct";

            case "deriv2":
                return "Deriv2";

            default:
                return name.Substring(0, 1).ToUpper() + name.Substring(1);
        }
    }

    // The functions that are methods of the class SciNumerics (a class has 511 methods at most): the others are methods of Sci.
    static HashSet<String> __numerics = new HashSet<String>(new String[] {
        "quad", "simpson", "romberg", "fzero", "bisect", "newton", "secant", "fmin", "deriv", "deriv2", "grad", "jacobian", "fminsearch", "fminunc", "lsqnonlin",
        "ode", "odestiff", "gamma", "gammaln", "digamma", "erf", "erfc", "erfinv", "expm1", "factorial", "nchoosek", "beta", "gammainc", "betainc",
        "besselj", "bessely", "besseli", "besselk", "fft2", "ifft2", "conv", "fftfreq", "dct", "idct", "hann", "hamming", "blackman",
        "sparse", "speye", "full", "nnz", "cg", "bicgstab"
    });

    // The functions that give several results ([Q, R] = qr(A);): the name and the count of the results. [a, b] = f(x); is a call of the method F2 of Sci.
    static HashSet<String> __multi = new HashSet<String>(new String[] {
        "qr/2", "lu/3", "eig/2", "eigsym/2", "svd/3", "sort/2", "min/2", "max/2", "quad/2", "ode/2", "odestiff/2", "fminsearch/2", "fminunc/2", "lsqnonlin/2", "meshgrid/2", "cg/2", "bicgstab/2"
    });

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
        return Target(method) + "(" + a + ")";
    }

    static String Sci(String method, String a, String b)
    {
        return Target(method) + "(" + a + ", " + b + ")";
    }

    static String Sci(String method, String[] args)
    {
        return Target(method) + "(" + String.Join(", ", args) + ")";
    }

    // The method of Sci, or of SciNumerics (MethodOf gives "SciNumerics.Quad" for the functions that are in that class).
    static String Target(String method)
    {
        return method.IndexOf("SciNumerics.") == 0 ? "System.ScientificComputing." + method : "System.ScientificComputing.Sci." + method;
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
            result[k] = indexes[k].Replace("$end", size);
        }

        return result;
    }

    static Boolean IsName(String text)
    {
        if (text.Length == 0)
            return false;

        Int32 first = text.Length > 1 && text[0] == '@' ? 1 : 0;       // @name is a name

        for (Int32 k = first; k < text.Length; k++)
        {
            Char c = text[k];
            Boolean letter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
            Boolean digit = c >= '0' && c <= '9';

            if (!letter && !(digit && k > first))
                return false;
        }

        return true;
    }

    static Int32 __temps = 0;

    // `$base` is where the indexed value is. `end` is the size of its dimension, so the value is written twice: a name is, and any other value (a call,
    // a bracket, another index) is kept once in a variable of a function that is called at once (a name that the code cannot write): `(A + 1)[end - 1]`.
    static String Chain(String primary, String[] suffixes)
    {
        String text = primary;

        for (Int32 k = 0; k < suffixes.Length; k++)
        {
            if (suffixes[k].IndexOf("Sci.Dim($base") >= 0 && !IsName(text))
            {
                String temp = "__t" + (__temps++);
                text = "(() => { var " + temp + " = " + text + "; return " + suffixes[k].Replace("$base", temp) + "; })()";
            }
            else
                text = suffixes[k].Replace("$base", text);
        }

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

    // [a, b] = f(x); and let [a, b] = f(x);: the results of a function that has several (a tuple); the function of the host gives the tuple itself.
    static String Multi(String name, String[] names, String[] args, Boolean declare)
    {
        String call = name + "(" + String.Join(", ", args) + ")";

        if (__functions.Contains(name))
        {
            if (!__multi.Contains(name + "/" + names.Length))
                return Fail("the function " + name + " has not " + names.Length + " results");

            call = Sci("SciNumerics." + __Pascal(name) + names.Length, args);
        }

        return (declare ? "var (" : "(") + String.Join(", ", names) + ") = " + call + ";";
    }

    // `let f = x => x * 2;`: a lambda that is kept in a variable has numbers (Double) as params and as its result: Func<Double, Double>, (a, b) => ... is
    // Func<Double, Double, Double>. A lambda that has other types is a `fn`.
    static String LetLambda(String name, Int32 count, String lambda)
    {
        String types = "System.Double";
        for (Int32 k = 0; k < count; k++)
            types += ", System.Double";

        return "System.Func<" + types + "> " + name + " = " + lambda + ";";
    }

    // `let n = e;`: a variable, or a lambda (the text of a lambda starts with its params: `x => ...`, `(a, b) => ...`).
    static String LetValue(String name, String value)
    {
        Int32 count = LambdaParams(value);

        return count > 0? LetLambda(name, count, value) : "var " + name + " = " + value + ";";
    }

    // The number of the params when the text is a lambda, else 0.
    static Int32 LambdaParams(String text)
    {
        Int32 k = 0;

        if (text.Length > 0 && text[0] == '(')
        {
            Int32 close = text.IndexOf(')');
            if (close < 0 || text.IndexOf(" => ", close) != close + 1)
                return 0;

            String[] names = text.Substring(1, close - 1).Split(',');
            for (Int32 n = 0; n < names.Length; n++)
            {
                if (!IsName(names[n].Trim()))
                    return 0;
            }

            return names.Length;
        }

        while (k < text.Length && text[k] != ' ')
            k++;

        return k > 0 && IsName(text.Substring(0, k)) && text.IndexOf(" => ", k) == k? 1 : 0;
    }

    // The range a .. b of `for i in a .. b step s`: the call of Range gets the step (the range of a negative step goes down: 10 .. 0 step -2).
    static String Stepped(String range, String step)
    {
        String start = Target("Range") + "(";
        Int32 depth = 0;
        Int32 last = range.Length - 1;

        if (range.IndexOf(start) != 0 || range[last] != ')')
            return Fail("step is for a range: for i in a .. b step s { }");

        // The first bracket has to be closed by the last one: it is one call.
        for (Int32 k = start.Length - 1; k < range.Length; k++)
        {
            if (range[k] == '(')
                depth++;
            else if (range[k] == ')')
            {
                depth--;
                if (depth == 0 && k != last)
                    return Fail("step is for a range: for i in a .. b step s { }");
            }
        }

        return range.Substring(0, last) + ", " + step + ")";
    }

    // `break;` and `continue;` are written as `$break;` and `$continue;` until a loop has them: the body of a loop makes them the statements of C#, and
    // what a block still has of them at its end is outside of any loop.
    static String Loop(String[] body)
    {
        return String.Join(" ", body).Replace("$break;", "break;").Replace("$continue;", "continue;");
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
        if (text.IndexOf("$break;") >= 0 || text.IndexOf("$continue;") >= 0)
            return Fail("break and continue are for the statements of a for or a while");

        return (result == null ? "System.Double" : result) + " " + name + "(" + String.Join(", ", parameters) + ") { " + text.Replace("$return", "return") + " }";
    }

    // The statements run in a function that is called at once: the variables of the host are its variables, and its last expression is the value of the block.
    static String Block(String[] statements, String last)
    {
        if (statements.Length == 0)
        {
            if (last == null)
                return Fail("the code is empty");

            if (last.IndexOf("$end") >= 0)
                return Fail("end is for the indexes: A[end - 1]");

            return last;
        }

        String text = String.Join(" ", statements);
        if (text.IndexOf("$end") >= 0 || (last != null && last.IndexOf("$end") >= 0))
            return Fail("end is for the indexes: A[end - 1]");

        if (text.IndexOf("$break;") >= 0 || text.IndexOf("$continue;") >= 0)
            return Fail("break and continue are for the statements of a for or a while");

        // `return x;` is the value of the block: the end of the block has to have one too.
        if (last == null && text.IndexOf("$return ") >= 0)
            return Fail("a block that returns a value ends with an expression");

        text = "(() => { " + text.Replace("$return", "return");

        if (last != null)
            text += " return " + last + ";";

        return text + " })()";
    }

    // The body of a lambda that has statements: `x => { let y = x * 2; y + 1 }` or with `return y + 1;`. Like a block, its last expression (or a `return`) is its value; it sees
    // the variables around it.
    static String LambdaBody(String[] statements, String last)
    {
        String text = String.Join(" ", statements);
        if (text.IndexOf("$end") >= 0 || (last != null && last.IndexOf("$end") >= 0))
            return Fail("end is for the indexes: A[end - 1]");

        if (text.IndexOf("$break;") >= 0 || text.IndexOf("$continue;") >= 0)
            return Fail("break and continue are for the statements of a for or a while");

        if (statements.Length == 0 && last == null)
            return Fail("the body of the lambda is empty");

        text = text.Replace("$return", "return");
        if (last != null)
            text += " return " + last + ";";

        return "{ " + text + " }";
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
