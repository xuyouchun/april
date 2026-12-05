/*
 *  System.dll
 *
 *  CodeWriter: writes the text of C# that has many lines (statements, blocks) with its indentation (System.Compiler.Languages).
 *
 *      CodeWriter writer = new CodeWriter();
 *      writer.Line("Int32 total = 0;");
 *      writer.Open("for (Int32 i = 0; i < n; i++)");           // the line, then { and the lines that follow are inside
 *      writer.Line("total += i;");
 *      writer.Close();                                         // }
 *      String text = writer.ToString();
 *
 *  The texts that a block gives are read by the compiler, whose lexer does not care about the lines: the indentation is for the one who reads the text
 *  (`april lang translate`).
 */

using Text;

namespace Compiler.Languages;

////////// ////////// ////////// ////////// //////////

public sealed class CodeWriter : IStringable
{
    private StringBuilder __builder = new StringBuilder();
    private Int32 __level;
    private String __indent;

    public CodeWriter() : this("    ") { }

    // The text of an indentation level: four spaces by default.
    public CodeWriter(String indent)
    {
        __indent = indent;
    }

    // The level of the indentation now.
    public Int32 Level => __level;

    // A line (it has no line end): the text may have many lines, each one is indented.
    public CodeWriter Line(String text)
    {
        Int32 start = 0;
        while (true)
        {
            Int32 end = text.IndexOf('\n', start);
            String part = end < 0? text.Substring(start) : text.Substring(start, end - start);

            if (part.Length > 0)
            {
                for (Int32 k = 0; k < __level; k++)
                    __builder.Append(__indent);

                __builder.Append(part);
            }

            __builder.Append('\n');

            if (end < 0)
                break;

            start = end + 1;
        }

        return this;
    }

    // An empty line.
    public CodeWriter Line()
    {
        __builder.Append('\n');
        return this;
    }

    // A line that ends with `{`, and the level goes in: `Open("if (x)")` ... `Close()`.
    public CodeWriter Open(String head)
    {
        if (head.Length > 0)
            Line(head);

        Line("{");
        __level++;
        return this;
    }

    // The level goes out, and `}` (and the tail, `Close(";")` for a statement that ends so).
    public CodeWriter Close() => Close("");

    public CodeWriter Close(String tail)
    {
        if (__level == 0)
            throw new InvalidOperationException("Close without Open");

        __level--;
        return Line("}" + tail);
    }

    // The text that was written.
    public String ToString() => __builder.ToString();
}
