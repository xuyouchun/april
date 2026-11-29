
/*
 *  System.dll
 *
 */


////////// ////////// ////////// ////////// //////////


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
    public static Void SetOut(IO.TextWriter? writer)
    {
        __out = writer;
    }

    // The writer of Console.Error (the text that is written by it).
    public static Void SetError(IO.TextWriter? writer)
    {
        __error = writer;
    }

    public static Void SetIn(IO.TextReader? reader)
    {
        __in = reader;
    }

    public static Void Write(String? value)
    {
        if (__out != null)
        {
            __out.Write(value);
            return;
        }

        Internal.Console_WriteString(value);
    }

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
    public static Void Write(String format, params Object[] args)
    {
        Write(String.Format(format, args));
    }

    public static Void WriteLine(String format, params Object[] args)
    {
        WriteLine(String.Format(format, args));
    }

    // The next line of the input, null at the end of the input.
    public static String? ReadLine() => __in != null? __in.ReadLine() : Internal.Console_ReadLine();

    public static Void WriteLine()
    {
        Write("\n");
    }

    // A type, a member (Console.WriteLine(x.GetType())): the name of it.
    public static Void Write(Reflection.Type? value)
    {
        Write(value == null? "" : value.ToString());
    }

    public static Void WriteLine(Reflection.Type? value)
    {
        WriteLine(value == null? "" : value.ToString());
    }

    // The text of the value (a struct, an enum, an object): its ToString().
    public static Void Write(Object? value)
    {
        Write(Utilities.ObjectUtility.ToString(value));
    }

    public static Void WriteLine(Object? value)
    {
        WriteLine(Utilities.ObjectUtility.ToString(value));
    }

    public static Void Write(Char value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteChar(value);
    }

    public static Void WriteLine(Char value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteCharLine(value);
    }

    public static Void Write(Int8 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteInt8(value);
    }

    public static Void WriteLine(Int8 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteInt8Line(value);
    }

    public static Void Write(UInt8 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteUInt8(value);
    }

    public static Void WriteLine(UInt8 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteUInt8Line(value);
    }

    public static Void Write(Int16 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteInt16(value);
    }

    public static Void WriteLine(Int16 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteInt16Line(value);
    }

    public static Void Write(UInt16 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteUInt16(value);
    }

    public static Void WriteLine(UInt16 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteUInt16Line(value);
    }

    public static Void Write(Int32 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteInt32(value);
    }

    public static Void WriteLine(Int32 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteInt32Line(value);
    }

    public static Void Write(UInt32 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteUInt32(value);
    }

    public static Void WriteLine(UInt32 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteUInt32Line(value);
    }

    public static Void Write(Int64 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteInt64(value);
    }

    public static Void WriteLine(Int64 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteInt64Line(value);
    }

    public static Void Write(UInt64 value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteUInt64(value);
    }

    public static Void WriteLine(UInt64 value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteUInt64Line(value);
    }

    public static Void Write(Single value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteSingle(value);
    }

    public static Void WriteLine(Single value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteSingleLine(value);
    }

    public static Void Write(Double value)
    {
        if (__out != null)
        {
            __out.Write(value.ToString());
            return;
        }

        Internal.Console_WriteDouble(value);
    }

    public static Void WriteLine(Double value)
    {
        if (__out != null)
        {
            __out.WriteLine(value.ToString());
            return;
        }

        Internal.Console_WriteDoubleLine(value);
    }

    public static Void Write(Boolean value)
    {
        Write(value.ToString());
    }

    public static Void WriteLine(Boolean value)
    {
        WriteLine(value.ToString());
    }

};








