/*
 *  System.dll
 *
 *  TextWriter and TextReader: the base of the writers and the readers of text (StreamWriter, StreamReader, StringWriter, StringReader,
 *  the console); Console.Out, Console.Error and Console.In are of them.
 */

using Text;

namespace IO;

////////// ////////// ////////// ////////// //////////

// A writer of text: the classes that derive from it write a string, the other members make the text of the values and call it.
public abstract class TextWriter : IDisposable
{
    // The end of a line (\n).
    public virtual String NewLine => "\n";

    public abstract Void Write(String? value);

    public virtual Void WriteLine(String? value)
    {
        Write(value);
        Write(NewLine);
    }

    public virtual Void WriteLine()
    {
        Write(NewLine);
    }

    public virtual Void Write(Char value) => Write(value.ToString());

    public virtual Void Write(Boolean value) => Write(value.ToString());

    public virtual Void Write(Int32 value) => Write(value.ToString());

    public virtual Void Write(UInt32 value) => Write(value.ToString());

    public virtual Void Write(Int64 value) => Write(value.ToString());

    public virtual Void Write(UInt64 value) => Write(value.ToString());

    public virtual Void Write(Single value) => Write(value.ToString());

    public virtual Void Write(Double value) => Write(value.ToString());

    public virtual Void Write(Object? value) => Write(Utilities.ObjectUtility.ToString(value));

    public virtual Void Write(String format, params Object[] args) => Write(String.Format(format, args));

    public Void WriteLine(Char value) => WriteLine(value.ToString());

    public Void WriteLine(Boolean value) => WriteLine(value.ToString());

    public Void WriteLine(Int32 value) => WriteLine(value.ToString());

    public Void WriteLine(UInt32 value) => WriteLine(value.ToString());

    public Void WriteLine(Int64 value) => WriteLine(value.ToString());

    public Void WriteLine(UInt64 value) => WriteLine(value.ToString());

    public Void WriteLine(Single value) => WriteLine(value.ToString());

    public Void WriteLine(Double value) => WriteLine(value.ToString());

    public Void WriteLine(Object? value) => WriteLine(Utilities.ObjectUtility.ToString(value));

    public Void WriteLine(String format, params Object[] args) => WriteLine(String.Format(format, args));

    public virtual Void Flush()
    {
    }

    public virtual Void Close()
    {
        Flush();
    }

    public Void Dispose()
    {
        Close();
    }
}

////////// ////////// ////////// ////////// //////////

// A reader of text.
public abstract class TextReader : IDisposable
{
    // The next character, -1 at the end.
    public abstract Int32 Read();

    // The next character, that is not read: -1 at the end.
    public abstract Int32 Peek();

    // The next line without its end (\n or \r\n), null at the end.
    public virtual String? ReadLine()
    {
        if (Peek() < 0)
            return null;

        StringBuilder line = new StringBuilder();

        while (true)
        {
            Int32 c = Read();
            if (c < 0 || c == 10)
                break;

            if (c == 13)
            {
                if (Peek() == 10)
                    Read();

                break;
            }

            line.Append(((Char)c).ToString());
        }

        return line.ToString();
    }

    // All the text that is left.
    public virtual String ReadToEnd()
    {
        StringBuilder text = new StringBuilder();

        for (Int32 c = Read(); c >= 0; c = Read())
            text.Append(((Char)c).ToString());

        return text.ToString();
    }

    // Reads up to count characters into the buffer, returns the number that was read.
    public virtual Int32 Read(Char[] buffer, Int32 index, Int32 count)
    {
        if (index < 0 || count < 0 || index > buffer.Length - count)
            throw new OutOfRangeException();

        Int32 n = 0;
        while (n < count)
        {
            Int32 c = Read();
            if (c < 0)
                break;

            buffer[index + n] = (Char)c;
            n++;
        }

        return n;
    }

    public virtual Void Close()
    {
    }

    public Void Dispose()
    {
        Close();
    }
}

////////// ////////// ////////// ////////// //////////

// A writer of text into a string.
public class StringWriter : TextWriter
{
    public StringWriter()
    {
        __builder = new StringBuilder();
    }

    public StringWriter(StringBuilder builder)
    {
        __builder = builder;
    }

    public StringBuilder GetStringBuilder() => __builder;

    public override Void Write(String? value)
    {
        if (value != null)
            __builder.Append(value);
    }

    // The text that was written.
    public String ToString() => __builder.ToString();

    private StringBuilder __builder;
}

// A reader of text from a string.
public class StringReader : TextReader
{
    public StringReader(String text)
    {
        if (text == null)
            throw new ArgumentException();

        __text = text;
    }

    public override Int32 Read()
    {
        if (__position >= __text.Length)
            return -1;

        Int32 c = (Int32)__text[__position];
        __position++;

        return c;
    }

    public override Int32 Peek() => __position >= __text.Length? -1 : (Int32)__text[__position];

    public override String ReadToEnd()
    {
        String rest = __text.Substring(__position);
        __position = __text.Length;

        return rest;
    }

    private String __text;
    private Int32 __position;
}

////////// ////////// ////////// ////////// //////////

// The standard output and the standard error as writers.
internal class ConsoleWriter : TextWriter
{
    public ConsoleWriter(Boolean error)
    {
        __error = error;
    }

    public override Void Write(String? value)
    {
        if (value == null)
            return;

        if (__error)
            Internal.Console_WriteError(value);
        else
            Internal.Console_WriteString(value);
    }

    public override Void WriteLine(String? value)
    {
        String text = value == null? "" : value;

        if (__error)
            Internal.Console_WriteErrorLine(text);
        else
            Internal.Console_WriteStringLine(text);
    }

    private Boolean __error;
}

// The standard input as a reader: the lines of Console.ReadLine.
internal class ConsoleReader : TextReader
{
    public override Int32 Read()
    {
        if (!__Fill())
            return -1;

        Int32 c = __position < __line.Length? (Int32)__line[__position] : 10;
        __position++;

        return c;
    }

    public override Int32 Peek()
    {
        if (!__Fill())
            return -1;

        return __position < __line.Length? (Int32)__line[__position] : 10;
    }

    // The line that is read, with the end of the line.
    private Boolean __Fill()
    {
        if (__line != null && __position <= __line.Length)
            return true;

        __line = Internal.Console_ReadLine();
        __position = 0;

        return __line != null;
    }

    private String? __line;
    private Int32 __position;
}
