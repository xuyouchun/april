
/*
 *  System.dll
 *
 */


////////// ////////// ////////// ////////// //////////


/// <summary>Represents the standard input, output and error streams of the program. Reads and writes text.</summary>
/// <summary lang="zh">表示程序的标准输入、输出和错误流，用于读写文本。</summary>
public static class Console
{
    // The writer that SetOut gave (null: the standard output).
    private static IO.TextWriter? __out;
    private static IO.TextWriter? __error;
    private static IO.TextReader? __in;

    private static IO.TextWriter? __standardOut;
    private static IO.TextWriter? __standardError;
    private static IO.TextReader? __standardIn;

    // The standard output, the standard error and the standard input as a writer and a reader (the ones that SetOut, SetError and
    // SetIn gave, when they were called).
    /// <summary>The standard output writer (or the one that <see cref="SetOut"/> gave).</summary>
    /// <summary lang="zh">标准输出写入器（或 SetOut 设置的写入器）。</summary>
    public static IO.TextWriter Out
    {
        get
        {
            if (__out != null)
                return __out;

            if (__standardOut == null)
                __standardOut = new IO.ConsoleWriter(false);

            return __standardOut;
        }
    }

    /// <summary>The standard error writer (or the one that <see cref="SetError"/> gave).</summary>
    /// <summary lang="zh">标准错误写入器（或 SetError 设置的写入器）。</summary>
    public static IO.TextWriter Error
    {
        get
        {
            if (__error != null)
                return __error;

            if (__standardError == null)
                __standardError = new IO.ConsoleWriter(true);

            return __standardError;
        }
    }

    /// <summary>The standard input reader (or the one that <see cref="SetIn"/> gave).</summary>
    /// <summary lang="zh">标准输入读取器（或 SetIn 设置的读取器）。</summary>
    public static IO.TextReader In
    {
        get
        {
            if (__in != null)
                return __in;

            if (__standardIn == null)
                __standardIn = new IO.ConsoleReader();

            return __standardIn;
        }
    }

    // The text that Write and WriteLine make goes to the writer (SetOut(null) goes back to the standard output).
    /// <summary>Sets the writer that <see cref="Out"/> gives.</summary>
    /// <summary lang="zh">设置 Out 返回的写入器。</summary>
    /// <param name="writer">The new writer; null goes back to the standard output.</param>
    public static Void SetOut(IO.TextWriter? writer)
    {
        __out = writer;
    }

    // The writer of Console.Error (the text that is written by it).
    /// <summary>Sets the writer that <see cref="Error"/> gives.</summary>
    /// <summary lang="zh">设置 Error 返回的写入器。</summary>
    /// <param name="writer">The new writer; null goes back to the standard error.</param>
    public static Void SetError(IO.TextWriter? writer)
    {
        __error = writer;
    }

    /// <summary>Sets the reader that <see cref="In"/> gives.</summary>
    /// <summary lang="zh">设置 In 返回的读取器。</summary>
    /// <param name="reader">The new reader; null goes back to the standard input.</param>
    public static Void SetIn(IO.TextReader? reader)
    {
        __in = reader;
    }

    /// <summary>Writes a text to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入文本。</summary>
    /// <param name="value">The text to write; null writes nothing.</param>
    public static Void Write(String? value)
    {
        if (__out != null)
        {
            __out.Write(value);
            return;
        }

        Internal.Console_WriteString(value);
    }

    /// <summary>Writes a text and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入文本和换行符。</summary>
    /// <param name="value">The text to write; null writes only the line terminator.</param>
    public static Void WriteLine(String? value)
    {
        if (__out != null)
        {
            __out.WriteLine(value);
            return;
        }

        Internal.Console_WriteStringLine(value == null? "" : value);
    }

    // The text that String.Format makes.
    /// <summary>Writes a text that is formatted to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入格式化后的文本。</summary>
    /// <param name="format">The format: {0}, {1} ... are the places of the arguments.</param>
    /// <param name="args">The values that are written.</param>
    public static Void Write(String format, params Object[] args)
    {
        Write(String.Format(format, args));
    }

    /// <summary>Writes a text that is formatted and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入格式化后的文本和换行符。</summary>
    /// <param name="format">The format: {0}, {1} ... are the places of the arguments.</param>
    /// <param name="args">The values that are written.</param>
    public static Void WriteLine(String format, params Object[] args)
    {
        WriteLine(String.Format(format, args));
    }

    // The next line of the input, null at the end of the input.
    /// <summary>Reads a line of text from the standard input.</summary>
    /// <summary lang="zh">从标准输入读取一行文本。</summary>
    /// <returns>The line without its terminator; null at the end of the input.</returns>
    public static String? ReadLine() => __in != null? __in.ReadLine() : Internal.Console_ReadLine();

    /// <summary>Writes the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入换行符。</summary>
    public static Void WriteLine()
    {
        Write("\n");
    }

    // The text of the value (a struct, an enum, an object): its ToString().
    /// <summary>Writes the text of an object to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入对象的文本。</summary>
    /// <param name="value">The object; its ToString() is written, null writes nothing.</param>
    public static Void Write(Object? value)
    {
        Write(Utilities.ObjectUtility.ToString(value));
    }

    /// <summary>Writes the text of an object and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入对象的文本和换行符。</summary>
    /// <param name="value">The object; its ToString() is written, null writes only the line terminator.</param>
    public static Void WriteLine(Object? value)
    {
        WriteLine(Utilities.ObjectUtility.ToString(value));
    }

    /// <summary>Writes a character to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入字符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(Char value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteChar(value);
    }

    /// <summary>Writes a character and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入字符和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(Char value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteCharLine(value);
    }

    /// <summary>Writes an 8-bit signed integer to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入8 位有符号整数。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(Int8 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteInt8(value);
    }

    /// <summary>Writes an 8-bit signed integer and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入8 位有符号整数和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(Int8 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteInt8Line(value);
    }

    /// <summary>Writes an 8-bit unsigned integer to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入8 位无符号整数。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(UInt8 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteUInt8(value);
    }

    /// <summary>Writes an 8-bit unsigned integer and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入8 位无符号整数和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(UInt8 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteUInt8Line(value);
    }

    /// <summary>Writes a 16-bit signed integer to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入16 位有符号整数。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(Int16 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteInt16(value);
    }

    /// <summary>Writes a 16-bit signed integer and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入16 位有符号整数和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(Int16 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteInt16Line(value);
    }

    /// <summary>Writes a 16-bit unsigned integer to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入16 位无符号整数。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(UInt16 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteUInt16(value);
    }

    /// <summary>Writes a 16-bit unsigned integer and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入16 位无符号整数和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(UInt16 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteUInt16Line(value);
    }

    /// <summary>Writes a 32-bit signed integer to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入32 位有符号整数。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(Int32 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteInt32(value);
    }

    /// <summary>Writes a 32-bit signed integer and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入32 位有符号整数和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(Int32 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteInt32Line(value);
    }

    /// <summary>Writes a 32-bit unsigned integer to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入32 位无符号整数。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(UInt32 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteUInt32(value);
    }

    /// <summary>Writes a 32-bit unsigned integer and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入32 位无符号整数和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(UInt32 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteUInt32Line(value);
    }

    /// <summary>Writes a 64-bit signed integer to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入64 位有符号整数。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(Int64 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteInt64(value);
    }

    /// <summary>Writes a 64-bit signed integer and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入64 位有符号整数和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(Int64 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteInt64Line(value);
    }

    /// <summary>Writes a 64-bit unsigned integer to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入64 位无符号整数。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(UInt64 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteUInt64(value);
    }

    /// <summary>Writes a 64-bit unsigned integer and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入64 位无符号整数和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(UInt64 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteUInt64Line(value);
    }

    /// <summary>Writes a single-precision floating-point number to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入单精度浮点数。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(Single value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteSingle(value);
    }

    /// <summary>Writes a single-precision floating-point number and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入单精度浮点数和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(Single value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteSingleLine(value);
    }

    /// <summary>Writes a double-precision floating-point number to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入双精度浮点数。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(Double value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteDouble(value);
    }

    /// <summary>Writes a double-precision floating-point number and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入双精度浮点数和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(Double value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteDoubleLine(value);
    }

    /// <summary>Writes a Boolean value to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入布尔值。</summary>
    /// <param name="value">The value to write.</param>
    public static Void Write(Boolean value)
    {
        Write(value.ToString());
    }

    /// <summary>Writes a Boolean value and the line terminator to the standard output.</summary>
    /// <summary lang="zh">向标准输出写入布尔值和换行符。</summary>
    /// <param name="value">The value to write.</param>
    public static Void WriteLine(Boolean value)
    {
        WriteLine(value.ToString());
    }

};








