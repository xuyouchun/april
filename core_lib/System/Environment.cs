/*
 *  System.dll
 *
 *  Environment: what the system gives to the program.
 */

////////// ////////// ////////// ////////// //////////

// Information of the system. For now only the time since the start, and the new line.
public static class Environment
{
    // The milliseconds that the clock that only goes on has counted (its zero is not defined: use the differences).
    public static Int64 TickCount64 => Internal.Time_MonotonicTicks() / TimeSpan.TicksPerMillisecond;

    // The same, in an Int32 that goes round to the negative numbers after 24.9 days, as in .NET.
    public static Int32 TickCount => (Int32)(TickCount64 & 0xFFFFFFFF);

    // The end of a line.
    public static String NewLine => "\n";

    // The number of the processors of the machine.
    public static Int32 ProcessorCount => Internal.Environment_ProcessorCount();

    // The id of the process.
    public static Int32 ProcessId => Internal.Environment_ProcessId();

    public static String MachineName => Internal.Environment_MachineName();

    public static String UserName => Internal.Environment_UserName();

    public static Boolean Is64BitProcess => true;

    // The current directory (the one that the relative paths are from).
    public static String CurrentDirectory => IO.Directory.GetCurrentDirectory();

    // The value of a variable of the environment, null if there is none.
    public static String? GetEnvironmentVariable(String name)
    {
        if (name == null || name.Length == 0)
            throw new ArgumentException();

        return Internal.Environment_GetVariable(name);
    }

    // Sets a variable of the environment of the process (a null or empty value removes it).
    public static Void SetEnvironmentVariable(String name, String? value)
    {
        if (name == null || name.Length == 0 || name.Contains('='))
            throw new ArgumentException();

        if (Internal.Environment_SetVariable(name, value == null || value.Length == 0? null : value) != 0)
            throw new InvalidOperationException("the variable could not be set");
    }

    // The text with the names of the variables of the environment between % (%PATH%) replaced by their values.
    public static String ExpandEnvironmentVariables(String text)
    {
        String result = "";
        Int32 k = 0;

        while (k < text.Length)
        {
            Int32 end = text[k] == '%'? text.IndexOf('%', k + 1) : -1;
            if (end > k + 1)
            {
                String? value = Internal.Environment_GetVariable(text.Substring(k + 1, end - k - 1));
                if (value != null)
                {
                    result += value;
                    k = end + 1;
                    continue;
                }
            }

            result += text[k].ToString();
            k++;
        }

        return result;
    }

    // The command line of the program: its name, then its arguments (the ones after `--` in `april run`).
    public static String[] GetCommandLineArgs()
    {
        Int32 count = Internal.Environment_ArgumentCount();
        String[] words = new String[count];

        for (Int32 k = 0; k < count; k++)
            words[k] = Internal.Environment_GetArgument(k) ?? "";

        return words;
    }

    // The arguments of the program, without its name: what Main(String[] args) gets.
    public static String[] GetProgramArguments()
    {
        Int32 count = Internal.Environment_ArgumentCount();
        if (count < 1)
            return new String[0];

        String[] words = new String[count - 1];
        for (Int32 k = 1; k < count; k++)
            words[k - 1] = Internal.Environment_GetArgument(k) ?? "";

        return words;
    }

    // The exit code of the process when the program ends (the result of Main sets it).
    public static Int32 ExitCode
    {
        get { return Internal.Environment_GetExitCode(); }
        set { Internal.Environment_SetExitCode(value); }
    }

    // Ends the process with the code (the files that are open and the output are flushed by the system).
    public static Void Exit(Int32 exitCode)
    {
        Internal.Environment_Exit(exitCode);
    }
}
