/*
 *  April.DevTools.Processes.dll
 *
 *  IdeLog: a log file for the diagnosis of the IDE (~/.april-ide/ide.log, or the file that APRIL_IDE_LOG names): a line for each event, with the time and the
 *  thread. It never fails (a log that cannot be written is silent), and it is cut when it is big.
 */

using System;
using System.IO;
using System.Threading;

public static class IdeLog
{
    private static string? __path;
    private static object __lock = new object();
    private static bool __started;

    public const int MaxLength = 2000000;

    public static string Path
    {
        get
        {
            if (__path != null)
                return __path;

            string? env = Environment.GetEnvironmentVariable("APRIL_IDE_LOG");
            if (!string.IsNullOrEmpty(env))
                return env;

            string? home = Environment.GetEnvironmentVariable("USERPROFILE");
            if (string.IsNullOrEmpty(home))
                home = Environment.GetEnvironmentVariable("HOME");

            if (string.IsNullOrEmpty(home))
                home = ".";

            return home.Replace('\\', '/') + "/.april-ide/ide.log";
        }
        set { __path = value; }
    }

    // One line: time, the thread, the text.
    public static void Write(string text)
    {
        lock (__lock)
        {
            try
            {
                string path = Path;
                string? dir = System.IO.Path.GetDirectoryName(path);
                if (dir != null && dir.Length > 0 && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                if (!__started)
                {
                    __started = true;
                    if (File.Exists(path) && File.ReadAllText(path).Length > MaxLength)
                        File.Delete(path);

                    File.AppendAllText(path, "---- " + DateTime.Now.ToString() + " ----\n");
                }

                File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss.fff") + " [" + Thread.CurrentThread.ManagedThreadId + "] " + text + "\n");
            }
            catch (Exception)
            {
            }
        }
    }

    public static void Write(string where, Exception e)
    {
        Write(where + " failed: " + e.Message + "\n" + e.StackTrace);
    }
}
